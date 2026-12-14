using Microsoft.EntityFrameworkCore;
using PosCloud.Application.Common.Exceptions;
using PosCloud.Application.Common.Interfaces;
using PosCloud.Application.Features.Fiscal.Dtos;
using PosCloud.Domain.Enums;

namespace PosCloud.Application.Features.Fiscal;

public class FiscalQueueService : IFiscalQueueService
{
    private readonly IApplicationDbContext _db;

    /// <summary>
    /// Chekni qayta urinish oynasi: savdodan keyingi 20 soniya ichida vaqtinchalik xato
    /// qaytsa chek navbatga qaytariladi (agent 5s'da bir tortadi — ~3-4 urinish), oynadan
    /// keyin ham chiqmasa Failed bo'ladi va boshqa jo'natilmaydi.
    /// 20 soniya kassa ekranining kutish vaqti bilan bir xil: mijoz ketguncha QR chiqmasa,
    /// keyin fiskalizatsiya qilishning ma'nosi yo'q — agent chekni JORIY vaqt bilan yuboradi
    /// (Receipt.Time hozirgi soatdan olinadi), ya'ni soliqqa sana siljib tushadi.
    /// </summary>
    private static readonly TimeSpan RetryWindow = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Qo'shimcha qalqon: oyna ichida ham urinishlar soni cheksiz bo'lmasin (agent poll
    /// oralig'i juda kichik sozlangan holat uchun).
    /// </summary>
    private const int MaxFiscalRetries = 30;

    private readonly ISystemErrorRecorder _errors;

    public FiscalQueueService(IApplicationDbContext db, ISystemErrorRecorder errors)
    {
        _db = db;
        _errors = errors;
    }

    public async Task<IReadOnlyList<PendingReceiptDto>> GetPendingAsync(int max, string? terminalId = null, CancellationToken cancellationToken = default)
    {
        max = Math.Clamp(max, 1, 100);
        terminalId = string.IsNullOrWhiteSpace(terminalId) ? null : terminalId.Trim();

        var query = _db.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Include(s => s.Receipt)
            // Qaytarish cheki asl fiskal chekka bog'lanadi (RefundInfo) — asl chek rekvizitlari kerak.
            .Include(s => s.OriginalSale).ThenInclude(o => o!.Receipt)
            // Chek sarlavhasi (VMQ-943, 1–3-bandlar): tashkilot nomi, STIR, savdo manzili —
            // agent chekni o'zi chop etganda kerak.
            .Include(s => s.Branch).ThenInclude(b => b!.Organization)
            .Where(s => s.Receipt != null && s.Receipt.FiscalStatus == FiscalStatus.Queued);

        // terminalId berilsa — faqat shu stantsiyaning cheklari (har terminalda o'z moduli/agenti).
        // Bo'sh bo'lsa — barcha cheklar (bitta agentli eski rejim, ortga moslik).
        if (terminalId is not null)
            query = query.Where(s => s.TerminalId == terminalId);

        var sales = await query
            .OrderBy(s => s.CreatedAt)
            .Take(max)
            .ToListAsync(cancellationToken);

        return sales.Select(PendingReceiptDto.FromEntity).ToList();
    }

    public async Task ApplyResultAsync(Guid saleId, FiscalResultDto result, CancellationToken cancellationToken = default)
    {
        var receipt = await _db.Receipts
            .FirstOrDefaultAsync(r => r.SaleId == saleId, cancellationToken);

        if (receipt is null)
        {
            throw new NotFoundException($"Chek topilmadi (SaleId): {saleId}");
        }

        if (result.Success)
        {
            receipt.FiscalStatus = FiscalStatus.Registered;
            receipt.FiscalSign = result.FiscalSign;
            receipt.FiscalModuleId = result.FiscalModuleId;
            receipt.FiscalRegistrationNumber = result.FiscalRegistrationNumber;
            receipt.FiscalReceiptNumber = result.FiscalReceiptNumber;
            receipt.QrCodeUrl = result.QrCodeUrl;
            receipt.FiscalizedAt = result.FiscalizedAt ?? DateTime.UtcNow;
            receipt.ErrorMessage = null;
            receipt.FiscalRetryCount = 0;
        }
        else
        {
            // Xato matnini har doim saqlaymiz (audit ko'rinishi uchun).
            receipt.ErrorMessage = result.ErrorMessage;

            // Qayta urinish oynasi tugagan bo'lsa — xato turidan qat'i nazar boshqa urinmaymiz:
            // kechikkan chekni endi fiskalizatsiya qilish sanani buzadi.
            var retryWindowOver = DateTime.UtcNow - receipt.CreatedAt > RetryWindow;

            // Oyna ichidagi vaqtinchalik (aniq ro'yxatga OLINMAGAN, o'z-o'zidan tuzaladigan) xato —
            // chekni navbatga qaytarib qayta urinamiz (modul qaytib ulanadi, soat tuzaladi).
            // Doimiy yoki noaniq (double-reg xavfi bor) xato — Failed qoldirib qo'lda ko'riladi.
            if (!retryWindowOver && IsTransient(result.ErrorMessage) && receipt.FiscalRetryCount < MaxFiscalRetries)
            {
                receipt.FiscalRetryCount++;
                receipt.FiscalStatus = FiscalStatus.Queued;
            }
            else
            {
                receipt.FiscalStatus = FiscalStatus.Failed;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Yakuniy fiskal xato — SuperAdmin "Xatoliklar"ga (tashkilot bo'yicha guruhlanadi; chek tafsiloti yozilmaydi).
        if (!result.Success && receipt.FiscalStatus == FiscalStatus.Failed)
        {
            var sale = await _db.Sales.AsNoTracking()
                .Where(s => s.Id == saleId)
                .Select(s => new { s.OrganizationId, s.BranchId, s.TerminalId, s.ReceiptNumber })
                .FirstOrDefaultAsync(cancellationToken);
            await _errors.RecordAsync(new SystemErrorEntry
            {
                Source = Domain.Enums.SystemErrorSource.Fiscal,
                Level = Domain.Enums.SystemErrorLevel.Error,
                Message = $"Fiskal chek ro'yxatdan o'tmadi: {result.ErrorMessage ?? "noma'lum xato"}",
                Details = $"Chek: {sale?.ReceiptNumber}; kassa: {sale?.TerminalId}; urinishlar: {receipt.FiscalRetryCount}",
                ErrorType = "fiscal",
                Location = "FiscalQueueService.ApplyResult",
                OrganizationId = sale?.OrganizationId,
                BranchId = sale?.BranchId,
                Device = sale?.TerminalId
            }, cancellationToken);
        }
    }

    /// <summary>
    /// Xato o'z-o'zidan tuzaladigan va chek modulda ANIQ ro'yxatga olinmagan (qayta urinish
    /// xavfsiz — double-registratsiya xavfi yo'q) turdami. Faqat aniq belgilangan xatolar
    /// vaqtinchalik hisoblanadi; notanish yoki noaniq (timeout — modul ro'yxatga olgan bo'lishi
    /// mumkin) xatolar Failed bo'ladi.
    /// </summary>
    private static bool IsTransient(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return false;

        // Barchasi: (a) modulga umuman yetib bormagan yoki (b) applet chekни QABUL QILMAGAN
        // (SWError) — ya'ni fiskal belgi berilmagan, shuning uchun qayta urinish xavfsiz.
        string[] transientMarkers =
        {
            "FiscalDrive/List",           // modul topilmadi (ulanmagan/drayver ko'rmayapti)
            "modul topilmadi",
            "DATETIME_IS_IN_THE_PAST",    // kompyuter soati orqada — soat tuzalgach o'tadi
            "SEND_ALL_RECEIPTS_FIRST",    // modul to'lgan — OFD sinxronidan keyin o'tadi
            "LOCKED_SYNC_WITH_SERVER",
            "FISCAL_DRIVE_LOCKED",        // YT modul qulflangan — chek ro'yxatga olinmagan, sinxrondan keyin o'tadi
            "fiscal drive locked",        // eski agent versiyalari xom matni
            "(GetTXID)",                  // ro'yxatga olishdan OLDINGI bosqich — qayta urinish xavfsiz
            "TXID qaytarmadi",
            "actively refused",           // drayver ishlamayapti (WinSock 10061)
            "Connection refused",
            "No connection could be made"
        };

        return transientMarkers.Any(m => error.Contains(m, StringComparison.OrdinalIgnoreCase));
    }
}
