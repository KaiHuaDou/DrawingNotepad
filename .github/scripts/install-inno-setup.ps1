$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

# 跟随 Inno Setup 7.x 的最新稳定版：版本号与下载地址从 GitHub Release 动态解析，
# 避免硬编码版本随时间过期。未认证的 API 按出口 IP 限流（60 次/小时），
# CI 中应通过 GITHUB_TOKEN 提高额度。
$headers = @{
    'User-Agent' = 'LightBoard-CI'
    'Accept'     = 'application/vnd.github+json'
}
if ($env:GITHUB_TOKEN) {
    $headers['Authorization'] = "Bearer $($env:GITHUB_TOKEN)"
}

$releases = Invoke-RestMethod 'https://api.github.com/repos/jrsoftware/issrc/releases?per_page=100' -Headers $headers
$latest = $releases |
    Where-Object { -not $_.prerelease -and $_.tag_name -match '^is-7_\d+_\d+$' } |
    ForEach-Object {
        [pscustomobject]@{
            Version = [version]($_.tag_name -replace '^is-', '' -replace '_', '.')
            Release = $_
        }
    } |
    Sort-Object Version -Descending |
    Select-Object -First 1
if (-not $latest) {
    throw '未在 Release 中找到 Inno Setup 7.x 稳定版本'
}

$version = $latest.Version.ToString()
$asset = $latest.Release.assets | Where-Object { $_.name -match '^innosetup-.*-x64\.exe$' } | Select-Object -First 1
if (-not $asset) {
    throw "Inno Setup $version 的发布中未找到 x64 安装包"
}
Write-Host "Inno Setup 版本：$version"

# 供 workflow 以 steps.<id>.outputs.version 生成缓存 key
if ($env:GITHUB_OUTPUT) {
    "version=$version" >> $env:GITHUB_OUTPUT
}

$major = $version.Split('.')[0]
$installer = Join-Path $env:RUNNER_TEMP $asset.name

Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $installer

# -ArgumentList 的数组元素以空格拼接且不自动加引号：含空格的 /DIR 会被拆成多个参数，
# 因此不指定安装目录，使用安装包的默认目录。
$process = Start-Process -FilePath $installer -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
if ($process.ExitCode -notin @(0, 3010)) {
    throw "Inno Setup 安装失败：退出码 $($process.ExitCode)"
}

$candidates = @(Join-Path $env:ProgramFiles "Inno Setup $major\ISCC.exe")
if (${env:ProgramFiles(x86)}) {
    $candidates += Join-Path ${env:ProgramFiles(x86)} "Inno Setup $major\ISCC.exe"
}

$iscc = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    throw "未找到 ISCC.exe。候选路径：$($candidates -join '; ')"
}

if ($env:GITHUB_ENV) {
    "ISCC=$iscc" >> $env:GITHUB_ENV
}
Write-Host "ISCC: $iscc"
