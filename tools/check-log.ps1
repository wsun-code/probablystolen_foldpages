#Requires -Version 7
<#
.SYNOPSIS
    检查本模组在最近一次运行里的加载与钩子情况。按四层排查法（加载 → 钩子 → 逻辑）分层输出。

.DESCRIPTION
    只读日志，不改任何东西。第 3 层（逻辑问题）需要看游戏内行为，本脚本不做判断。

.PARAMETER LogPath
    Player.log 路径；省略时取 LocalLow 下该游戏的 Player.log。

.PARAMETER Tail
    每类结果最多显示最后多少行。

.EXAMPLE
    pwsh -File .\tools\check-log.ps1
#>
[CmdletBinding()]
param(
    [string]$LogPath,
    [int]$Tail = 20
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $LogPath) {
    # LocalLow 的位置只取决于 Windows 用户配置，与机器无关。
    $LogPath = Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log'
}

if (-not (Test-Path -LiteralPath $LogPath)) {
    throw "找不到日志：$LogPath`n游戏至少要在部署之后启动过一次。"
}

$log = Get-Item -LiteralPath $LogPath
Write-Host "日志：$($log.FullName)"
Write-Host "最后写入：$($log.LastWriteTime)  （现在：$(Get-Date)）"
Write-Host ''

function Show-Section {
    param(
        [string]$Title,
        [string]$Pattern,
        [string]$Hint
    )

    Write-Host "── $Title ─────────────────────────────"
    $matches = @(Select-String -LiteralPath $LogPath -Pattern $Pattern -Encoding utf8 | Select-Object -Last $Tail)
    if ($matches.Count -eq 0) {
        Write-Host '  （无匹配）'
        if ($Hint) { Write-Host "  $Hint" }
    }
    else {
        $matches | ForEach-Object { Write-Host "  $($_.Line.Trim())" }
    }
    Write-Host ''
}

Show-Section -Title '第 1 层：ModLoader 对本模组的审计' -Pattern 'audit: fold_pages|Registered .*FoldPages|scan refused' `
    -Hint '没有 audit 行 = 模组目录没被扫到。检查 $GAME\Mods\fold_pages\manifest.xml 是否存在。'

Show-Section -Title '第 1 层：扫描器拒绝 / 加载错误' -Pattern 'scan refused|payload-file|Failed to load|has no <Capabilities>' `
    -Hint '空着是好事。命中 payload-file 时清掉模组目录里的多余可执行文件。'

Show-Section -Title '第 2 层：模组自身日志' -Pattern '\[FoldPages\]' `
    -Hint '没有 [FoldPages] Init = DLL 没被初始化：新模组默认禁用，需在 Mods 菜单启用+信任后重启。'

Show-Section -Title '第 2 层：钩子处理器异常' -Pattern "\[ModHook\] '.*' handler .* threw|\[ModHook\].*threw" `
    -Hint '空着是好事。有则说明某个钩子处理器抛异常，功能会静默失效。'

# 只按 Init 日志是否存在下结论，避免把推断写成事实。
$hasInit = Select-String -LiteralPath $LogPath -Pattern '\[FoldPages\] Init' -Encoding utf8 -Quiet
Write-Host '── 结论 ─────────────────────────────────'
if ($hasInit) {
    Write-Host '  本次运行初始化到了本模组。若功能仍不生效，进入第 2/3 层：确认钩子被触发、补丁命中。'
}
else {
    Write-Host '  本次运行**没有**初始化本模组。按顺序排：'
    Write-Host '    1) 模组是否出现在 Mods 列表 → 不在 = manifest/DLL 结构问题；'
    Write-Host '    2) 是否启用并信任 → 新 ID 默认禁用；'
    Write-Host '    3) 是否重启 → 启用后必须重启才加载。'
}
