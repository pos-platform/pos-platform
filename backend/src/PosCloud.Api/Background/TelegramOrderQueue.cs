using System.Threading.Channels;
using PosCloud.Application.Features.Telegram;

namespace PosCloud.Api.Background;

/// <summary>Telegram buyurtma xabarlari navbati (so'rov Telegram'ni kutmaydi).</summary>
public class TelegramOrderQueue : ITelegramOrderQueue
{
    public const int Capacity = 1000;

    private readonly Channel<TelegramOrderEvent> _channel = Channel.CreateBounded<TelegramOrderEvent>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });

    private readonly ILogger<TelegramOrderQueue> _logger;

    public TelegramOrderQueue(ILogger<TelegramOrderQueue> logger)
    {
        _logger = logger;
    }

    public void Enqueue(TelegramOrderEvent evt)
    {
        if (!_channel.Writer.TryWrite(evt))
            _logger.LogWarning("Telegram navbati to'la, xabar tashlab yuborildi: {OrderId}", evt.OrderId);
    }

    public ChannelReader<TelegramOrderEvent> Reader => _channel.Reader;
}

/// <summary>Navbatdagi Telegram xabarlarini ketma-ket yuboradi.</summary>
public class TelegramOrderDispatchService : BackgroundService
{
    private readonly TelegramOrderQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramOrderDispatchService> _logger;

    public TelegramOrderDispatchService(TelegramOrderQueue queue, IServiceScopeFactory scopeFactory,
        ILogger<TelegramOrderDispatchService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var evt in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<ITelegramOrderNotificationService>();
                    await service.HandleAsync(evt, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Telegram xabari yuborilmadi: {OrderId}", evt.OrderId);
                    BackgroundErrors.Report(_scopeFactory, "TelegramOrder", ex, level: PosCloud.Domain.Enums.SystemErrorLevel.Warning);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ilova to'xtatilmoqda.
        }
    }
}
