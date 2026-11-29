using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 游戏私有成员的全部反射访问集中在这里（构建期由 FPL001 强制）。一律 AccessTools +
    /// typeof(具体游戏类型)：计算类型上的反射会被模组扫描器判成 reflection-external，
    /// 目标不是 typeof 字面量、或不属于 Assembly-CSharp，则分别由 FPL002、FPL003 拦下。
    /// </summary>
    internal static class Reflect
    {
        private static readonly FieldInfo PlateField = AccessTools.Field(typeof(MachineryPanel), "plate");
        private static readonly FieldInfo WindowTitleField = AccessTools.Field(typeof(PixelWindow), "titleText");
        private static readonly FieldInfo HeaderButtonsField = AccessTools.Field(typeof(PixelWindow), "headerButtons");
        private static readonly FieldInfo LabelIconField = AccessTools.Field(typeof(MachineryLabel), "icon");
        private static readonly MethodInfo WidthSetter = AccessTools.PropertySetter(typeof(MachineryPanel), "widthPixels");
        private static readonly MethodInfo HeightSetter = AccessTools.PropertySetter(typeof(MachineryPanel), "heightPixels");

        private static readonly FieldInfo PanelWidth = AccessTools.Field(typeof(MachineryPanel), "requestedWidth");
        private static readonly FieldInfo PanelHeight = AccessTools.Field(typeof(MachineryPanel), "requestedHeight");
        private static readonly FieldInfo IntakeWidth = AccessTools.Field(typeof(MachineryIntake), "requestedWidth");
        private static readonly FieldInfo IntakeHeight = AccessTools.Field(typeof(MachineryIntake), "requestedHeight");
        private static readonly FieldInfo StackWidth = AccessTools.Field(typeof(MachineryStack), "requestedWidth");
        private static readonly FieldInfo StackHeight = AccessTools.Field(typeof(MachineryStack), "requestedHeight");
        private static readonly FieldInfo TabsWidth = AccessTools.Field(typeof(MachineryTabs), "requestedWidth");
        private static readonly FieldInfo TabsHeight = AccessTools.Field(typeof(MachineryTabs), "requestedHeight");
        private static readonly FieldInfo TextWidth = AccessTools.Field(typeof(MachineryText), "requestedWidth");
        private static readonly FieldInfo SliderWidth = AccessTools.Field(typeof(MachinerySlider), "requestedWidth");
        private static readonly FieldInfo RangeSliderWidth = AccessTools.Field(typeof(MachineryRangeSlider), "requestedWidth");
        private static readonly FieldInfo ProgressBarWidth = AccessTools.Field(typeof(MachineryProgressBar), "requestedWidth");

        private static bool sizeSetterWarned;
        private static bool requestedResetErrorLogged;

        /// <summary>页面 bevel 框节点；折叠时拉成竖条并复用其边框。</summary>
        internal static TreeNodeRender Plate(MachineryPanel panel)
        {
            try
            {
                if (PlateField == null || panel == null || panel.handler == null)
                {
                    return null;
                }

                TreeNodeRender plate = PlateField.GetValue(panel) as TreeNodeRender;
                if (plate != null)
                {
                    return plate;
                }

                // 兜底：MachineryPanel 构造时 plate 是 handler 的第 0 个 child。
                if (panel.handler.rectTransform != null && panel.handler.rectTransform.childCount > 0)
                {
                    return panel.handler.rectTransform.GetChild(0).GetComponent<TreeNodeRender>();
                }
            }
            catch (Exception e)
            {
                Log.Error("reflect plate", e);
            }

            return null;
        }

        internal static TreeNodeRender TitleText(PixelWindow window)
        {
            try
            {
                return WindowTitleField?.GetValue(window) as TreeNodeRender;
            }
            catch (Exception e)
            {
                Log.Error("reflect titleText", e);
                return null;
            }
        }

        /// <summary>
        /// 标题栏右侧被 header 按钮占用的宽度（每个 width + 2 间距）；原版没有，为其它模组
        /// 以后追加预留。
        /// </summary>
        internal static int HeaderButtonsOccupied(PixelWindow window)
        {
            try
            {
                if (HeaderButtonsField?.GetValue(window) is System.Collections.IEnumerable buttons)
                {
                    int total = 0;
                    foreach (object entry in buttons)
                    {
                        if (entry is MachineryButton button && !button.isHidden && button.widthPixels > 0)
                        {
                            total += button.widthPixels + 2;
                        }
                    }

                    return total;
                }
            }
            catch (Exception e)
            {
                Log.Error("reflect headerButtons", e);
            }

            return 0;
        }

        /// <summary>图标标签的 Sprite；文本标签为 null。</summary>
        internal static Sprite LabelIcon(MachineryLabel label)
        {
            try
            {
                return LabelIconField?.GetValue(label) as Sprite;
            }
            catch (Exception e)
            {
                Log.Error("reflect label icon", e);
                return null;
            }
        }

        /// <summary>
        /// 折叠页必须对 row 表现为“宽=折条宽、高=折条最小高”，而不是自然尺寸。
        /// </summary>
        internal static void SetPanelWidth(MachineryPanel panel, int value)
        {
            if (panel == null)
            {
                return;
            }

            if (WidthSetter == null)
            {
                WarnSizeSetter();
                return;
            }

            try
            {
                WidthSetter.Invoke(panel, new object[] { value });
            }
            catch (Exception e)
            {
                if (!sizeSetterWarned)
                {
                    sizeSetterWarned = true;
                    Log.Error("set widthPixels", e);
                }
            }
        }

        internal static void SetPanelHeight(MachineryPanel panel, int value)
        {
            if (panel == null)
            {
                return;
            }

            if (HeightSetter == null)
            {
                WarnSizeSetter();
                return;
            }

            try
            {
                HeightSetter.Invoke(panel, new object[] { value });
            }
            catch (Exception e)
            {
                if (!sizeSetterWarned)
                {
                    sizeSetterWarned = true;
                    Log.Error("set heightPixels", e);
                }
            }
        }

        // 原版把上一轮的布局尺寸记进 requestedWidth/requestedHeight，下一次 Validate 取
        // max(自然尺寸, requested)；清零它们，窗口才能按当前内容收缩（见 FoldUnpin）。
        internal static void ClearRequestedSize(MachineryPanel panel)
        {
            Zero(PanelWidth, panel);
            Zero(PanelHeight, panel);
        }

        internal static void ClearRequestedSize(MachineryIntake intake)
        {
            Zero(IntakeWidth, intake);
            Zero(IntakeHeight, intake);
        }

        internal static void ClearRequestedSize(MachineryStack stack)
        {
            Zero(StackWidth, stack);
            Zero(StackHeight, stack);
        }

        internal static void ClearRequestedSize(MachineryTabs tabs)
        {
            Zero(TabsWidth, tabs);
            Zero(TabsHeight, tabs);
        }

        internal static void ClearRequestedSize(MachineryText text)
        {
            Zero(TextWidth, text);
        }

        internal static void ClearRequestedSize(MachinerySlider slider)
        {
            Zero(SliderWidth, slider);
        }

        internal static void ClearRequestedSize(MachineryRangeSlider rangeSlider)
        {
            Zero(RangeSliderWidth, rangeSlider);
        }

        internal static void ClearRequestedSize(MachineryProgressBar progressBar)
        {
            Zero(ProgressBarWidth, progressBar);
        }

        private static void Zero(FieldInfo field, object target)
        {
            if (field == null || target == null)
            {
                return;
            }

            try
            {
                field.SetValue(target, 0);
            }
            catch (Exception e)
            {
                if (!requestedResetErrorLogged)
                {
                    requestedResetErrorLogged = true;
                    Log.Error("reset requested field " + field.Name, e);
                }
            }
        }

        private static void WarnSizeSetter()
        {
            if (sizeSetterWarned)
            {
                return;
            }

            sizeSetterWarned = true;
            Log.WarnOnce(
                "size-setter-missing",
                "MachineryPanel.widthPixels/heightPixels private setter was not found; "
                + "folded pages will keep their natural size in row layout (feature degraded).");
        }
    }
}
