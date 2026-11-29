#Requires -Version 7
<#
.SYNOPSIS
    编译本模组。

.DESCRIPTION
    构建路线、引用清单和反射门禁分析器都在项目文件里：dotnet build 会先构建 tools/lint
    的分析器工程，再编译本模组。游戏目录由 Local.props 或 GAME_DIR 提供。

.PARAMETER GameDir
    覆盖 Local.props / GAME_DIR 里的游戏安装目录。

.PARAMETER Configuration
    构建配置，默认 Release。

.EXAMPLE
    pwsh -File .\build.ps1
#>
[CmdletBinding()]
param(
    [string]$GameDir,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '找不到 dotnet。安装 .NET SDK 后重试。'
}

$projectRoot = $PSScriptRoot
$project = Join-Path $projectRoot 'fold_pages.csproj'
$outDll = Join-Path $projectRoot "bin\$Configuration\netstandard2.1\fold_pages.dll"

$arguments = @('build', $project, '-c', $Configuration, '--nologo')
if ($GameDir) {
    $arguments += "-p:GameDir=$GameDir"
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build 退出码 $LASTEXITCODE，编译失败。"
}

if (-not (Test-Path -LiteralPath $outDll)) {
    throw "构建产物不存在：$outDll"
}

$dll = Get-Item -LiteralPath $outDll
$hash = (Get-FileHash -LiteralPath $outDll -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host ''
Write-Host ("编译成功：{0}（{1:N0} 字节）" -f $dll.Name, $dll.Length)
Write-Host "sha256  : $hash"
Write-Host '下一步：dotnet build .\fold_pages.csproj -t:Deploy -c Release'
