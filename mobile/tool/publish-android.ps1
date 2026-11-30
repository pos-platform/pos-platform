<#
.SYNOPSIS
    Xo'ja Market Android ilovasini (APK) Play Market'siz tarqatish uchun build qiladi va serverga yuklaydi.

.DESCRIPTION
    1) pubspec.yaml dagi versiya bilan release APK yig'adi (android/key.properties dagi kalit bilan imzolanadi).
    2) latest.json yozadi (versiya, build raqami, hajm, sha256).
    3) -Upload bo'lsa: scp orqali serverdagi <ContentRoot>/updates/android ga yuklaydi
       (avval .tmp nomi bilan, so'ng nomini almashtiradi - yarim fayl berilmaydi).

    Foydalanuvchilar: https://poscloud.uz/download  (APK: /updates/android/xojamarket.apk)

    DIQQAT: har yangi versiyada pubspec.yaml dagi build raqamini (+N) oshiring, aks holda telefon
    "yangilash" sifatida o'rnatmaydi. Kalit (upload-keystore.jks) almashsa, eski ilova ustidan
    o'rnatib bo'lmaydi - kalitni yo'qotmang.

.EXAMPLE
    .\tool\publish-android.ps1 -Upload
    .\tool\publish-android.ps1            # faqat build, fayllar build/android-release ga
#>
param(
    [switch]$Upload,
    # SSH manzili. Berilmasa desktop/publish-target.json dagi "server" olinadi.
    [string]$Server,
    [string]$RemotePath = "/opt/posplatform/updates/android",
    [string]$ApiBaseUrl = "https://poscloud.uz",
    [string]$SentryDsn = ""
)

$ErrorActionPreference = "Stop"
$mobileDir = Split-Path -Parent $PSScriptRoot
Set-Location $mobileDir

# --- Imzo kaliti: debug imzoli APK keyingi yangilanishlarni buzadi, shuning uchun majburiy.
if (-not (Test-Path "android/key.properties")) {
    Write-Error "android/key.properties topilmadi - release kaliti kerak (docs/RELEASE.md, 1-2 bo'lim)."
    exit 1
}

# --- Versiya
$verLine = (Select-String -Path "pubspec.yaml" -Pattern '^version:\s*(\S+)').Matches[0].Groups[1].Value
$parts = $verLine.Split('+')
$version = $parts[0]
$build = if ($parts.Length -gt 1) { [int]$parts[1] } else { 1 }
Write-Host "Versiya: $version (build $build)" -ForegroundColor Cyan

# --- Build
$defines = @("--dart-define=API_BASE_URL=$ApiBaseUrl", "--dart-define=APP_ENV=production")
if ($SentryDsn) { $defines += "--dart-define=SENTRY_DSN=$SentryDsn" }
# flutter ogohlantirishlarni stderr'ga yozadi - ular xato emas, natijani exit code hal qiladi.
$ErrorActionPreference = "Continue"
# x86_64 (emulyator) olib tashlanadi - APK ~25 MB kichrayadi; haqiqiy telefonlar arm.
flutter build apk --release --target-platform android-arm,android-arm64 @defines
$ErrorActionPreference = "Stop"
if ($LASTEXITCODE -ne 0) { Write-Error "flutter build apk muvaffaqiyatsiz."; exit 1 }

$apkSrc = "build/app/outputs/flutter-apk/app-release.apk"
$outDir = "build/android-release"
New-Item -ItemType Directory -Force $outDir | Out-Null
$apk = Join-Path $outDir "xojamarket.apk"
Copy-Item $apkSrc $apk -Force

$size = (Get-Item $apk).Length
$sha = (Get-FileHash $apk -Algorithm SHA256).Hash.ToLowerInvariant()
$meta = [ordered]@{
    version     = $version
    build       = $build
    sizeBytes   = $size
    sha256      = $sha
    publishedAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
}
$metaPath = Join-Path $outDir "latest.json"
$meta | ConvertTo-Json | Set-Content -Path $metaPath -Encoding utf8
Write-Host ("APK: {0} ({1:N1} MB)" -f (Resolve-Path $apk), ($size / 1MB)) -ForegroundColor Green

if (-not $Upload) {
    Write-Host ""
    Write-Host "Serverga qo'lda yuklash: ikkala faylni $RemotePath ga qo'ying:"
    Write-Host "  $apk"
    Write-Host "  $metaPath"
    exit 0
}

# --- Upload
if (-not $Server) {
    $targetFile = Join-Path $mobileDir "../desktop/publish-target.json"
    if (Test-Path $targetFile) { $Server = (Get-Content $targetFile -Raw | ConvertFrom-Json).server }
}
if (-not $Server) { Write-Error "-Server berilmagan va desktop/publish-target.json topilmadi."; exit 1 }

ssh $Server "mkdir -p '$RemotePath'"
if ($LASTEXITCODE -ne 0) { Write-Error "ssh ulanmadi yoki papka yaratilmadi."; exit 1 }

scp $apk "${Server}:${RemotePath}/xojamarket.apk.tmp"
if ($LASTEXITCODE -ne 0) { Write-Error "scp muvaffaqiyatsiz - APK yuklanmadi."; exit 1 }
ssh $Server "mv '$RemotePath/xojamarket.apk.tmp' '$RemotePath/xojamarket.apk'"

# latest.json eng oxirida - sahifa yangi versiyani faqat APK to'liq tushgach ko'rsatadi.
scp $metaPath "${Server}:${RemotePath}/latest.json"
if ($LASTEXITCODE -ne 0) { Write-Error "scp muvaffaqiyatsiz - latest.json yuklanmadi."; exit 1 }

# Tekshirish
$check = Invoke-RestMethod "$ApiBaseUrl/updates/android/latest.json" -Headers @{ "Cache-Control" = "no-cache" }
if ($check.build -eq $build) {
    Write-Host "Serverda: $($check.version) (build $($check.build)) - $ApiBaseUrl/download" -ForegroundColor Green
} else {
    Write-Warning "Serverdagi latest.json build=$($check.build), kutilgan $build."
}

Write-Host ""
Write-Host "Eslatma: eski versiyadagilarga 'Yangilang' chiqishi uchun backend MobileApp:Android:LatestBuild = $build" -ForegroundColor Yellow
Write-Host "(majburiy qilish uchun MinSupportedBuild ham) qiymatini serverda yangilang."
