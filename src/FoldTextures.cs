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
    /// 运行时生成按钮的面板与加/减图案纹理。几何与配色由 FoldTheme 决定；纹理一律纯白、
    /// 透明底，由 Image.color 着色，因此不读文件、不需要 files 能力或图集条目。
    /// </summary>
    internal static class FoldTextures
    {
        private const int Size = FoldMetrics.ButtonSize; // 10
        private const int Length = Size - 2 * FoldTheme.InkInset;
        private const int Center = (Size - FoldTheme.InkThickness) / 2;

        private static Sprite face;
        private static Sprite minus;
        private static Sprite plus;

        internal static Sprite Face()
        {
            try
            {
                return face ?? (face = CreateFace());
            }
            catch (Exception e)
            {
                Log.Error("create fold face", e);
                return null;
            }
        }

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

        /// <summary>面板：四角按 FoldTheme.FaceCornerCut 整像素挖空，做像素风的假圆角。</summary>
        private static Sprite CreateFace()
        {
            Texture2D texture = NewTexture("FoldFace");

            Color32[] pixels = new Color32[Size * Size];
            Color32 fill = new Color32(255, 255, 255, 255);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = fill;
            }

            int cut = Mathf.Clamp(FoldTheme.FaceCornerCut, 0, Size / 2);
            if (cut > 0)
            {
                Color32 empty = new Color32(255, 255, 255, 0);
                for (int row = 0; row < cut; row++)
                {
                    for (int column = 0; column < cut; column++)
                    {
                        pixels[row * Size + column] = empty;
                        pixels[row * Size + (Size - 1 - column)] = empty;
                        pixels[(Size - 1 - row) * Size + column] = empty;
                        pixels[(Size - 1 - row) * Size + (Size - 1 - column)] = empty;
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return NewSprite(texture, "FoldFace");
        }

        private static Sprite Create(FoldGlyphKind kind)
        {
            Texture2D texture = NewTexture("FoldGlyph" + kind);

            Color32[] pixels = new Color32[Size * Size];
            Color32 ink = new Color32(255, 255, 255, 255);

            // SVG 的 y 轴朝下；纹理第 0 行在底部，FillRect 内部翻转。
            FillRect(pixels, FoldTheme.InkInset, Center, Length, FoldTheme.InkThickness, ink);
            if (kind == FoldGlyphKind.Plus)
            {
                FillRect(pixels, Center, FoldTheme.InkInset, FoldTheme.InkThickness, Length, ink);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return NewSprite(texture, "FoldGlyph" + kind);
        }

        private static Texture2D NewTexture(string name)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static Sprite NewSprite(Texture2D texture, string name)
        {
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, Size, Size),
                new Vector2(0.5f, 0.5f),
                1f,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = name;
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
