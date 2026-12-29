param([switch]$InstallPresentMon, [switch]$BuildOnly, [switch]$Admin, [switch]$Standard, [switch]$Setup)

$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'src'
$bin = Join-Path $PSScriptRoot 'bin'
$sensors = Join-Path $bin 'sensors'
$library = Join-Path $sensors 'LibreHardwareMonitorLib.dll'
$presentMon = Join-Path $bin 'PresentMon.exe'
$pawnInstaller = Join-Path $bin 'PawnIO_setup.exe'
$pawnHash = '1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032'
New-Item -ItemType Directory -Path $bin -Force | Out-Null

function Get-VerifiedDownload([string]$Uri, [string]$Hash, [string]$Destination) {
    $download = Join-Path $bin "$([guid]::NewGuid()).download"
    try {
        Invoke-WebRequest -UseBasicParsing -Uri $Uri -OutFile $download
        if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $Hash) {
            throw "SHA-256 inesperado em $Uri"
        }
        Move-Item -LiteralPath $download -Destination $Destination -Force
    } finally {
        if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download }
    }
}

if ($InstallPresentMon -or !(Test-Path -LiteralPath $presentMon)) {
    Get-VerifiedDownload 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.0/PresentMon-2.6.0-x64.exe' `
        'b2a706bc6ad475749e3b7e3409263aa1e6906d45bdcf993f6dbc0f660188f1af' $presentMon
}

if (!(Test-Path -LiteralPath $library)) {
    $zip = Join-Path $bin 'LibreHardwareMonitor.zip'
    $staging = Join-Path $bin "sensors-$([guid]::NewGuid())"
    try {
        Get-VerifiedDownload 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip' `
            '086d9f1b5a99e643edc2cfaaac16051685b551e4c5ac0b32a57c58c0e529c001' $zip
        Expand-Archive -LiteralPath $zip -DestinationPath $staging
        [IO.Directory]::Move($staging, $sensors)
    } finally {
        if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
        if (Test-Path -LiteralPath $staging) {
            $resolved = (Resolve-Path -LiteralPath $staging).ProviderPath
            if ((Split-Path -Parent $resolved) -eq (Resolve-Path -LiteralPath $bin).ProviderPath) {
                Remove-Item -LiteralPath $resolved -Recurse -Force
            }
        }
    }
}

$webViewWinForms = Join-Path $bin 'Microsoft.Web.WebView2.WinForms.dll'
if (!(Test-Path -LiteralPath $webViewWinForms)) {
    # WebView2 (Microsoft.Web.WebView2 1.0.4370.26), para a janela de configurações
    $nupkg = Join-Path $bin 'webview2.nupkg'
    Get-VerifiedDownload 'https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/1.0.4370.26' `
        '1c0dacac84b70109b3fd42f90c53a0ba942abc3a87590d7a4e0ccd86e4a06cf4' $nupkg
    $zip = Join-Path $bin 'webview2.zip'
    $extract = Join-Path $bin "webview2-$([guid]::NewGuid())"
    try {
        Copy-Item -LiteralPath $nupkg -Destination $zip -Force
        Expand-Archive -LiteralPath $zip -DestinationPath $extract
        Copy-Item -LiteralPath (Join-Path $extract 'lib\net462\Microsoft.Web.WebView2.Core.dll') -Destination $bin -Force
        Copy-Item -LiteralPath (Join-Path $extract 'lib\net462\Microsoft.Web.WebView2.WinForms.dll') -Destination $bin -Force
        Copy-Item -LiteralPath (Join-Path $extract 'runtimes\win-x64\native\WebView2Loader.dll') -Destination $bin -Force
    } finally {
        if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
        if (Test-Path -LiteralPath $nupkg) { Remove-Item -LiteralPath $nupkg }
        if (Test-Path -LiteralPath $extract) { Remove-Item -LiteralPath $extract -Recurse -Force }
    }
}
$uiSource = Join-Path $PSScriptRoot 'ui'
$uiTarget = Join-Path $bin 'ui'
New-Item -ItemType Directory -Path $uiTarget -Force | Out-Null
Copy-Item -Path (Join-Path $uiSource '*') -Destination $uiTarget -Recurse -Force

$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe = Join-Path $bin 'ZLOverlay.exe'
$icon = Join-Path $PSScriptRoot 'branding\zl-overlay.ico'
$preview = Join-Path $PSScriptRoot 'branding\game-preview.png'
$manifest = Join-Path $PSScriptRoot 'branding\app.manifest'
$files = @(Get-ChildItem -LiteralPath $source -Filter '*.cs' | ForEach-Object FullName)
$latestSource = (Get-Item -LiteralPath ($files + @($icon, $preview, $manifest, $PSCommandPath)) | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1).LastWriteTimeUtc
if (!(Test-Path -LiteralPath $exe) -or (Get-Item -LiteralPath $exe).LastWriteTimeUtc -lt $latestSource) {
    & $compiler /nologo /warnaserror+ /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$exe" "/win32icon:$icon" "/win32manifest:$manifest" "/resource:$preview,ZLOverlay.preview" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Management.dll /reference:Microsoft.CSharp.dll /reference:System.Web.Extensions.dll "/reference:$webViewWinForms" "/reference:$(Join-Path $bin 'Microsoft.Web.WebView2.Core.dll')" "/reference:$library" $files
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar. Se o FrameOverlay estiver aberto, feche-o pela bandeja e tente novamente.' }
}
[xml]$config = Get-Content -Raw -LiteralPath (Join-Path $sensors 'LibreHardwareMonitor.exe.config')
$binding = $config.configuration.runtime.assemblyBinding
$probing = $config.CreateElement('probing', $binding.NamespaceURI)
$probing.SetAttribute('privatePath', 'sensors')
$null = $binding.PrependChild($probing)
$config.Save("$exe.config")

$installedPawn = Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO' -Name DisplayVersion -ErrorAction SilentlyContinue
$pawnVersion = $null
$hasPawn = [version]::TryParse($installedPawn, [ref]$pawnVersion) -and $pawnVersion -ge [version]'2.2.0'
if ($Setup -and !$BuildOnly -and !$hasPawn) {
    if (!(Test-Path -LiteralPath $pawnInstaller)) {
        Get-VerifiedDownload 'https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe' $pawnHash $pawnInstaller
    }
    if ((Get-FileHash -LiteralPath $pawnInstaller -Algorithm SHA256).Hash -ne $pawnHash) {
        throw 'SHA-256 inesperado no instalador do PawnIO.'
    }
    Write-Host 'Instalando o PawnIO para habilitar sensores que precisam de acesso ao hardware.'
    $installation = Start-Process -FilePath $pawnInstaller -Verb RunAs -ArgumentList '-install','-silent' -Wait -PassThru
    if ($installation.ExitCode -eq 3010) { Write-Host 'Reinicie o Windows para concluir a configuração do PawnIO.' }
    elseif ($installation.ExitCode -ne 0) { throw "Falha ao instalar o PawnIO (código $($installation.ExitCode))." }
}

if (!$BuildOnly) {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    $elevated = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (($Admin -or !$Standard) -and !$elevated) { Start-Process -FilePath $exe -Verb RunAs }
    else { Start-Process -FilePath $exe }
}
