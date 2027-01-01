$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Не найден компилятор .NET Framework.' }

$framework = Split-Path -Parent $compiler
$uia = Join-Path $framework 'WPF\UIAutomationClient.dll'
$types = Join-Path $framework 'WPF\UIAutomationTypes.dll'
$base = Join-Path $framework 'WPF\WindowsBase.dll'
$release = Join-Path $root 'release'
$app = Join-Path $release 'EcoFlowWidget-Portable.exe'
$setup = Join-Path $release 'EcoFlowWidget-Setup.exe'
$oldPortable = Join-Path $release 'EcoFlowWidget-Portable'
$oldArchive = Join-Path $release 'EcoFlowWidget-Portable.zip'

New-Item -ItemType Directory -Path $release -Force | Out-Null
$releasePrefix = [IO.Path]::GetFullPath($release).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$oldPortableFull = [IO.Path]::GetFullPath($oldPortable)
if (-not $oldPortableFull.StartsWith($releasePrefix,[StringComparison]::OrdinalIgnoreCase)) {
    throw "Старая папка portable находится вне папки релиза: $oldPortableFull"
}
if (Test-Path -LiteralPath $oldArchive) { Remove-Item -LiteralPath $oldArchive -Force }
if (Test-Path -LiteralPath $oldPortable) {
    $expected = @('EcoFlowWidget.exe','portable.mode','README-Portable.txt')
    $actual = @(Get-ChildItem -LiteralPath $oldPortable -Force | ForEach-Object { $_.Name })
    if ($actual.Count -eq $expected.Count -and @($actual | Where-Object { $_ -notin $expected }).Count -eq 0) {
        Remove-Item -LiteralPath $oldPortable -Recurse -Force
    } else {
        throw "Старая папка portable содержит неизвестные файлы: $oldPortable"
    }
}

& $compiler /nologo /target:winexe /optimize+ /utf8output /codepage:65001 "/out:$app" /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,System.Security.dll "/reference:$uia" "/reference:$types" "/reference:$base" `
    (Join-Path $root 'Widget.cs') (Join-Path $root 'TaskbarWidget.cs') (Join-Path $root 'LayeredSurface.cs') `
    (Join-Path $root 'Strings.cs') (Join-Path $root 'Theme.cs') (Join-Path $root 'SettingsForm.cs')
if ($LASTEXITCODE -ne 0) { throw 'Сборка виджета не удалась.' }

$resource = "/resource:$app,EcoFlowWidget.exe"
& $compiler /nologo /target:winexe /optimize+ /utf8output /codepage:65001 "/out:$setup" /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,System.Security.dll $resource (Join-Path $root 'Setup.cs')
if ($LASTEXITCODE -ne 0) { throw 'Сборка установщика не удалась.' }

Write-Output "Установщик: $setup"
Write-Output "Портативная версия: $app"
