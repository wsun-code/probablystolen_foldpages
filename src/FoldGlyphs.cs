using System;
using UnityEngine;

namespace FoldPages
{
    internal enum FoldGlyphKind
    {
        Minus,
        Plus
    }

    /// <summary>
    /// 运行时生成加/减图案。设计源是 assets/minus.svg 与 assets/plus.svg（viewBox 10×10，
    /// 1 单位 = 1 个 UI 像素），几何参数见下方常量。纹理画纯白、透明底，由 Image.color
    /// 着色，因此底色与图案可独立切换 hover；不读文件，也就不需要 files 能力或图集条目。
    /// </summary>
    internal static class FoldGlyphs
    {
        private const int Size = FoldMetrics.ButtonSize; // 10
        private const int Inset = 1;
        private const int Thickness = 2;
        private const int Length = Size - 2 * Inset; // 8
        private const int Center = (Size - Thickness) / 2; // 4

        private static Sprite minus;
        private static Sprite plus;

        internal static Sprite Get(FoldGlyphKind kind)
        {
            try
            {
                switch (kind)
                {
                    case FoldGlyphKind.Minus:
                        return minus ?? (minus = Create(kind));
                    case FoldGlyphKind.Plus:
                        return plus ?? (plus = Create(kind));
                    default:
                        return null;
                }
            }
            catch (Exception e)
            {
                Log.Error("create fold glyph " + kind, e);
                return null;
            }
        }

        private static Sprite Create(FoldGlyphKind kind)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = "FoldGlyph" + kind;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;

            Color32[] pixels = new Color32[Size * Size];
            Color32 ink = new Color32(255, 255, 255, 255);

            // SVG 的 y 轴朝下；纹理第 0 行在底部，FillRect 内部翻转。
            FillRect(pixels, Inset, Center, Length, Thickness, ink);
            if (kind == FoldGlyphKind.Plus)
            {
                FillRect(pixels, Center, Inset, Thickness, Length, ink);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, Size, Size),
                new Vector2(0.5f, 0.5f),
                1f,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = "FoldGlyph" + kind;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void FillRect(
            Color32[] pixels,
            int x,
            int y,
            int width,
            int height,
            Color32 color)
        {
            for (int row = y; row < y + height; row++)
            {
                int textureRow = Size - 1 - row;
                int offset = textureRow * Size;
                for (int column = x; column < x + width; column++)
                {
                    pixels[offset + column] = color;
                }
            }
        }
    }
}
