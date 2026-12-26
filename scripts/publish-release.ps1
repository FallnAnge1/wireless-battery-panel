param([switch]$ValidateOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = [IO.File]::ReadAllText((Join-Path $root 'src\Hi98Battery.cs'))
$match = [regex]::Match($source, 'AssemblyFileVersion\("(\d+\.\d+\.\d+)\.0"\)')
if (!$match.Success) { throw 'Could not determine source version' }
$version = $match.Groups[1].Value
$tag = 'v' + $version
$downloads = Join-Path $root 'downloads'
$exe = Join-Path $downloads 'WirelessBatteryPanel.exe'
$zip = Join-Path $downloads "wireless-battery-panel-$tag-win-x64.zip"
$sums = Join-Path $downloads 'SHA256SUMS.txt'
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion -ne "$version.0") { throw 'Executable and source versions differ' }
$expected = @{}
foreach ($line in [IO.File]::ReadAllLines($sums)) {
    if ($line -match '^([a-fA-F0-9]{64})  (.+)$') { $expected[$Matches[2]] = $Matches[1] }
}
foreach ($file in @($exe, $zip)) {
    $name = [IO.Path]::GetFileName($file)
    if (!$expected.ContainsKey($name) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expected[$name]) { throw "Release checksum mismatch: $name" }
}
if ($ValidateOnly) { Write-Output "PASS: $tag release files, versions and checksums"; return }
if (!$env:GITHUB_REPOSITORY -or !$env:GITHUB_SHA) { throw 'Run publication from the GitHub Actions release job' }
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$notes = Join-Path $dist 'RELEASE_NOTES.md'
$body = @"
## $tag · 电量显示稳定性更新

- 键盘、鼠标分别缓存最近一次成功读取的电量。短暂中断时继续显示上次电量与采样时间，自动重试并在恢复后更新。
- 新增独立设置中心、深浅主题、设备排序和重命名，支持合并托盘与独立图标。单击托盘图标可显示或隐藏悬浮窗。
- 新增 24 小时和 7 天电量曲线，历史记录将使用缓存的时段留空。
- 增加罗技 HID++ 2.x 协议适配，具体型号兼容性待实机验证。

Windows x64 可直接运行 WirelessBatteryPanel.exe，ZIP 内含同一程序和使用说明。更新前请从托盘菜单退出旧版。SHA256SUMS.txt 提供文件校验值。
"@
Set-Content -LiteralPath $notes -Value $body -Encoding utf8
# This only creates a new release. Existing versions/assets are never overwritten.
$releaseArgs = @('release', 'create', $tag, $exe, $zip, $sums, '--repo', $env:GITHUB_REPOSITORY, '--target', $env:GITHUB_SHA, '--title', "无线设备电量 $tag · 电量显示稳定性更新", '--notes-file', $notes, '--latest')
& gh @releaseArgs
if ($LASTEXITCODE -ne 0) { throw 'Release publication failed; an existing version was not overwritten' }
