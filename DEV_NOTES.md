# fold_pages — 开发笔记

原版布局事实（页面/行/标题栏几何、私有成员、Show/Hide 调用点、存档 tag 机制）以反编译快照
`refs/Assembly-CSharp` 为准。

## 取舍

- **折叠不摘除面板、不重排。** 面板留着，读档序号与节点遍历顺序才不变。代价：折叠页的槽位
  仍在存档图里，快速转移/读档仍可落入，但其 GameObject 失活、不能直接拖放。若要求折叠页不
  参与自动落位，需在行内落位处另加过滤，那会改变原版语义。
- **上报尺寸与绘制尺寸分开。** 折叠页对 row 上报折条宽与折条最小高，窗口才能随展开页收缩；
  实际绘制高度取 `ResizePixels` 传回的行高，折条才能填满一行。两者缺一，折叠后要么窗口不
  变窄，要么折条短一截。
- **清零 requested 尺寸（`FoldUnpin`）。** 原版记着上一轮行高/列宽，不清则折叠最高页后窗口
  高度不收缩。代价：清理时刻窗口会按当前内容自然尺寸微调。
- **只失活 `panel.inner`。** 直接失活内容节点会被库存自身的 `Validate` 重新激活。
- **悬停用每帧鼠标矩形，不用 EventSystem。** 按钮显隐会让 enter/exit 反复触发；相机每帧从
  窗口当前所在 Canvas 解析，因为停靠会把窗口搬到 `RenderMode.ScreenSpaceCamera` 的画布上。
- **旋转标签按世界角点包围盒对齐**，不依赖 prefab pivot。
- **折条复用页面 plate 的 `BevelFrame` 作边框**，内部内缩 1px 纯色填充，相邻折条靠边框与
  1px 分隔线区分。
- **面板与图案都在运行时栅格化**（纯白纹理 + `Image.color`）而非 TMP 字形或 SVG/PNG：字重与
  字距会毁掉 10px 图形，SVG/PNG 则需要 `files` 能力或图集条目。面板四角整像素挖空，做像素风的
  假圆角；视觉参数集中在 `FoldTheme`。`assets/*.svg` 只是设计源，部署进 `Mods\` 会被目录审计
  判成 `payload-file`。
- **只支持单行窗口。** 多行时行宽是各行最大宽而非求和，标题公式不成立。

## 静态门禁

`dotnet build` 先由 `<MSBuild>` 任务构建 `tools/lint` 的分析器工程，再把它作为 analyzer 传给
编译；违规即 error：

- FPL001：反射调用只许出现在 `src/Reflect.cs`（该文件之外连 `using System.Reflection` 也禁）。
- FPL002：反射目标必须是 `typeof(...)` 字面量。
- FPL003：`typeof` 的类型必须由 `Assembly-CSharp` 声明。

分析器不做成 `ProjectReference`：消费方是 netstandard2.1，分析器按 Roslyn 的加载约定编译为
net10.0，MSBuild 不接受这个方向的项目引用；因此单独构建后用 `<Analyzer>` 项传入。

覆盖的入口是 `AccessTools`、`System.Type` 的 `Get*`、`System.Reflection` 成员与 `Traverse`；
`dynamic` 或第三方库内部完成的反射不在视野内，“只读 vs 窄写”的意图也无法静态判定。

## 风险与维护

- 暴露面是原版私有成员与方法名；游戏更新后必须按反编译快照复核，否则功能静默退化。
- `widthPixels/heightPixels` 的私有 setter 缺失不会崩溃：折叠页退回自然尺寸，行高不再收缩。
- 标题公式里的 chrome 宽度与关闭键、header 按钮相关；以后追加的 header 按钮已由
  `Reflect.HeaderButtonsOccupied` 计入，`isHidden` 的不计。
- Harmony 的 `PatchAll` 无法在 .NET 8 下离线验证（`BinaryFormatter` 被移除），补丁签名只能
  进游戏验证。
- 视觉层（折条边框观感、旋转文字方向、10px 按钮上 6×2 图案与假圆角的清晰度、悬停手感）无法静态验证。
