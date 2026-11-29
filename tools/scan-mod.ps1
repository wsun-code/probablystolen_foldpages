#Requires -Version 7
<#
.SYNOPSIS
    离线调用游戏自带的 ModScanner，检查 fold_pages.dll 会触发哪些能力/硬拒绝。

.DESCRIPTION
    游戏外直接加载 Assembly-CSharp.dll 并调用 ModScanner.Scan；扫描器只用 Mono.Cecil
    读程序集，不初始化 Unity。

    allowedReferences 必须模拟 ModLoader 的“游戏程序集 + 已安装模组程序集”集合；
    只传 DLL 自身会让 mscorlib/UnityEngine/Assembly-CSharp 等全部被误报
    unlisted-reference。这里用 Managed 目录下的全部 DLL 简单名。

    这是开发期工具，不部署进游戏。

.PARAMETER GameDir
    游戏安装目录；省略时取 Local.props 或 GAME_DIR。

.PARAMETER Dll
    待扫描的模组程序集，默认 build\fold_pages.dll。

.PARAMETER ModFolder
    可选的模组目录；传入后额外做 payload-file/未知资源审计。

.EXAMPLE
    pwsh -File .\tools\scan-mod.ps1
#>
[CmdletBinding()]
param(
    [string]$GameDir,
    [string]$Dll = (Join-Path $PSScriptRoot '..\bin\Release\netstandard2.1\fold_pages.dll'),
    [string]$ModFolder
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $projectRoot 'fold_pages.csproj'

if (-not $GameDir) {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw '找不到 dotnet。安装 .NET SDK 后重试。'
    }

    # 让 MSBuild 按 Directory.Build.props 的规则求值，避免脚本另读一份配置。
    $GameDir = (@(& dotnet msbuild $project -getProperty:GameDir -nologo) | Where-Object { $_.Trim() } | Select-Object -Last 1)
    if ($GameDir) {
        $GameDir = $GameDir.Trim()
    }
}

if (-not $GameDir) {
    throw '未设置 GameDir：复制 Local.props.example 为 Local.props 并填入游戏目录，或用 -GameDir 指定。'
}

$managed = Join-Path $GameDir 'Probably Stolen_Data\Managed'
if (-not (Test-Path -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll'))) {
    throw "找不到游戏程序集：$managed\Assembly-CSharp.dll"
}

$target = (Resolve-Path -LiteralPath $Dll).Path
$folder = $null
if ($ModFolder) {
    $folder = (Resolve-Path -LiteralPath $ModFolder).Path
}

$allowedReferences = @(
    Get-ChildItem -LiteralPath $managed -Filter '*.dll' -File |
        ForEach-Object { $_.BaseName }
)

# Assembly-CSharp 的依赖分散在 Managed\；默认探测目录不是它，逐个按简单名回填。
$resolver = [System.ResolveEventHandler]{
    param($sender, $eventArgs)

    $simpleName = ([System.Reflection.AssemblyName]::new($eventArgs.Name)).Name
    $candidate = Join-Path $managed ($simpleName + '.dll')
    if (Test-Path -LiteralPath $candidate) {
        return [System.Reflection.Assembly]::LoadFrom($candidate)
    }

    return $null
}

[System.AppDomain]::CurrentDomain.add_AssemblyResolve($resolver)
try {
    $gameAssembly = [System.Reflection.Assembly]::LoadFrom(
        (Join-Path $managed 'Assembly-CSharp.dll'))
    $scannerType = $gameAssembly.GetType('ModScanner', $true)
    $scanMethod = $scannerType.GetMethod(
        'Scan',
        [System.Reflection.BindingFlags]::Public -bor [System.Reflection.BindingFlags]::Static)

    $result = $scanMethod.Invoke($null, @(
        [string[]]@($target),
        [string[]]$allowedReferences,
        $folder,
        ($null -ne $folder)
    ))
}
catch [System.Reflection.TargetInvocationException] {
    throw $_.Exception.InnerException
}
finally {
    [System.AppDomain]::CurrentDomain.remove_AssemblyResolve($resolver)
}

Write-Host "DLL           : $target"
if ($folder) { Write-Host "folder        : $folder" }
Write-Host "Error         : $(if ($result.Error) { $result.Error } else { '<empty>' })"
Write-Host "Refused       : $($result.Refused)"
Write-Host "MethodsScanned: $($result.MethodsScanned)"
Write-Host "Capabilities  : $($result.Capabilities -join ', ')"
Write-Host "HardFlags     : $(if ($result.HardFlags.Count) { $result.HardFlags -join '; ' } else { '<empty>' })"
Write-Host "Findings      : $(if ($result.Findings.Count) { $result.Findings -join '; ' } else { '<empty>' })"
Write-Host "Pending       : $(if ($result.Pending.Count) { $result.Pending -join '; ' } else { '<empty>' })"

if ($result.Refused) {
    exit 1
}
