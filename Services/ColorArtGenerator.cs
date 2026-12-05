using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WizardControl.Services
{
    /// <summary>
    /// The style used by <see cref="ColorArtGenerator.Generate"/>.
    /// </summary>
    public enum ColorArtMode
    {
        /// <summary>
        /// Up to five colors are scattered as soft blobs across the image and
        /// blended smoothly where they meet (organic color-mix look).
        /// </summary>
        MixedColors,

        /// <summary>Colors blend left-to-right across the image.</summary>
        HorizontalGradient,

        /// <summary>Colors blend top-to-bottom down the image.</summary>
        VerticalGradient,

        /// <summary>Colors blend corner-to-corner (top-left to bottom-right).</summary>
        DiagonalGradient,

        /// <summary>Colors radiate outward from the center of the image.</summary>
        RadialGradient
    }

    /// <summary>
    /// Generates procedural square bitmap art (512x512 by default) from a
    /// palette of up to five colors. Useful anywhere a generated color image
    /// is needed instead of a file on disk.
    /// </summary>
    public static class ColorArtGenerator
    {
        /// <summary>Default output size in pixels.</summary>
        public const int DefaultSize = 512;

        /// <summary>Maximum number of palette colors supported.</summary>
        public const int MaxColors = 5;

        /// <summary>
        /// Generates a square bitmap from the supplied colors.
        /// </summary>
        /// <param name="colors">
        /// 1-5 colors. For <see cref="ColorArtMode.MixedColors"/> each color
        /// becomes a color blob; for the gradient modes they form the
        /// gradient stops (first to last along the gradient direction).
        /// </param>
        /// <param name="mode">The generation style.</param>
        /// <param name="size">Width and height of the output image.</param>
        /// <param name="seed">
        /// Random seed for <see cref="ColorArtMode.MixedColors"/> blob layout.
        /// The same seed always produces the same image. Ignored by gradient
        /// modes.
        /// </param>
        /// <param name="wrap">
        /// Gradient modes only: when true the palette loops so the last color
        /// blends back into the first at the far edge; when false the gradient
        /// ends on the last color.
        /// </param>
        /// <param name="weights">
        /// Optional per-color blend weights for
        /// <see cref="ColorArtMode.MixedColors"/> only. Must have the same
        /// length as <paramref name="colors"/> when supplied; each entry
        /// scales that color's influence (0 hides it, 1 is normal, higher
        /// values make the color dominate a larger area). Ignored by the
        /// gradient modes.
        /// </param>
        /// <returns>A 32bpp ARGB bitmap of <paramref name="size"/> x
        /// <paramref name="size"/> pixels.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="colors"/> is null.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="colors"/> is empty, contains more than
        /// <see cref="MaxColors"/> entries, or <paramref name="size"/> is
        /// less than 1.
        /// </exception>
        public static Bitmap Generate(
            IReadOnlyList<Color> colors,
            ColorArtMode mode = ColorArtMode.MixedColors,
            int size = DefaultSize,
            int seed = 0,
            bool wrap = true,
            IReadOnlyList<float>? weights = null)
        {
            if (colors == null)
                throw new ArgumentNullException(nameof(colors));
            if (colors.Count == 0)
                throw new ArgumentException(
                    "At least one color is required.",
                    nameof(colors));
            if (colors.Count > MaxColors)
                throw new ArgumentException(
                    $"At most {MaxColors} colors are supported.",
                    nameof(colors));
            if (size < 1)
                throw new ArgumentException(
                    "Size must be at least 1.",
                    nameof(size));
            if (weights != null && weights.Count != colors.Count)
                throw new ArgumentException(
                    "Weights must have the same count as colors.",
                    nameof(weights));

            // Normalize palette: single color duplicates to a pair so every
            // code path can assume >= 2 stops.
            Color[] palette = new Color[Math.Max(2, colors.Count)];
            for (int i = 0; i < palette.Length; i++)
            {
                palette[i] = colors[i % colors.Count];
            }

            Bitmap bmp = new Bitmap(
                size, size, PixelFormat.Format32bppArgb);

            BitmapData data =
                bmp.LockBits(
                    new Rectangle(0, 0, size, size),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppArgb);

            try
            {
                int stride = data.Stride;
                byte[] pixels =
                    new byte[stride * size];

                switch (mode)
                {
                    case ColorArtMode.MixedColors:
                        RenderMixedColors(
                            pixels, stride, size,
                            palette, seed, weights);
                        break;

                    case ColorArtMode.HorizontalGradient:
                        RenderGradient(
                            pixels, stride, size,
                            palette, GradientAxis.Horizontal,
                            wrap);
                        break;

                    case ColorArtMode.VerticalGradient:
                        RenderGradient(
                            pixels, stride, size,
                            palette, GradientAxis.Vertical,
                            wrap);
                        break;

                    case ColorArtMode.DiagonalGradient:
                        RenderGradient(
                            pixels, stride, size,
                            palette, GradientAxis.Diagonal,
                            wrap);
                        break;

                    case ColorArtMode.RadialGradient:
                        RenderRadialGradient(
                            pixels, stride, size,
                            palette, wrap);
                        break;
                }

                Marshal.Copy(
                    pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            return bmp;
        }

        // =========================================================
        // MIXED COLORS
        // =========================================================

        /// <summary>
        /// Scatters each palette color as a soft blob. Every pixel blends the
        /// nearby blobs by inverse distance, modulated by a low-frequency
        /// noise field so the boundaries flow organically instead of forming
        /// perfect circles.
        /// </summary>
        private static void RenderMixedColors(
            byte[] pixels,
            int stride,
            int size,
            Color[] palette,
            int seed,
            IReadOnlyList<float>? weights)
        {
            int count = palette.Length;

            // Anchor points: roughly one per color, spread across the image
            // with a little margin. Extra anchors (count > color count is
            // impossible, but a color can own two anchors when few colors
            // are given) keep 2-color mixes from looking like a bullseye.
            int anchorCount = Math.Max(count, 3);
            float[] ax = new float[anchorCount];
            float[] ay = new float[anchorCount];
            int[] ai = new int[anchorCount];

            Random rng = new Random(seed);
            for (int i = 0; i < anchorCount; i++)
            {
                float margin = size * 0.12f;
                ax[i] = margin +
                        (float)rng.NextDouble() *
                        (size - margin * 2f);
                ay[i] = margin +
                        (float)rng.NextDouble() *
                        (size - margin * 2f);
                ai[i] = i % count;
            }

            // Pre-multiply palette to floats once.
            float[] pr = new float[count];
            float[] pg = new float[count];
            float[] pb = new float[count];
            for (int i = 0; i < count; i++)
            {
                pr[i] = palette[i].R;
                pg[i] = palette[i].G;
                pb[i] = palette[i].B;
            }

            float inv = 1f / size;
            float maxDist = (float)Math.Sqrt(2.0) * size;

            for (int y = 0; y < size; y++)
            {
                int row = y * stride;
                float fy = y * inv;

                for (int x = 0; x < size; x++)
                {
                    float fx = x * inv;

                    // Domain-warp the coordinates so blob boundaries bend.
                    float nx = fx +
                        0.35f * Noise2(fx * 3f, fy * 3f, seed);
                    float ny = fy +
                        0.35f * Noise2(fx * 3f + 17f,
                                       fy * 3f + 31f, seed + 1);

                    float wr = 0f, wg = 0f, wb = 0f, wsum = 0f;

                    for (int i = 0; i < anchorCount; i++)
                    {
                        float dx = nx * size - ax[i];
                        float dy = ny * size - ay[i];
                        float d =
                            (float)Math.Sqrt(dx * dx + dy * dy) /
                            maxDist;

                        // Sharp falloff keeps colors distinct near their
                        // anchor while still blending at the edges.
                        float w = 1f / Math.Max(d, 0.02f);
                        w = w * w * w; // cube -> strong localization

                        if (weights != null)
                        {
                            // weights[] is indexed by palette color, and
                            // ai[i] already maps each anchor to its color.
                            // % guards the single-color case where the
                            // palette was duplicated to length 2.
                            w *= Math.Clamp(
                                weights[ai[i] % weights.Count], 0f, 4f);
                        }

                        int c = ai[i];
                        wr += w * pr[c];
                        wg += w * pg[c];
                        wb += w * pb[c];
                        wsum += w;
                    }

                    int p = row + x * 4;
                    pixels[p]     = (byte)(wb / wsum); // B
                    pixels[p + 1] = (byte)(wg / wsum); // G
                    pixels[p + 2] = (byte)(wr / wsum); // R
                    pixels[p + 3] = 255;               // A
                }
            }
        }

        // =========================================================
        // GRADIENTS
        // =========================================================

        private enum GradientAxis
        {
            Horizontal,
            Vertical,
            Diagonal
        }

        private static void RenderGradient(
            byte[] pixels,
            int stride,
            int size,
            Color[] palette,
            GradientAxis axis,
            bool wrap)
        {
            int stops = palette.Length;
            float inv = 1f / size;

            for (int y = 0; y < size; y++)
            {
                int row = y * stride;
                float fy = y * inv;

                for (int x = 0; x < size; x++)
                {
                    float fx = x * inv;

                    float t = axis switch
                    {
                        GradientAxis.Vertical => fy,
                        GradientAxis.Diagonal => (fx + fy) * 0.5f,
                        _ => fx
                    };

                    SamplePalette(palette, stops, t, wrap,
                                  out float r, out float g, out float b);

                    int p = row + x * 4;
                    pixels[p]     = (byte)b;
                    pixels[p + 1] = (byte)g;
                    pixels[p + 2] = (byte)r;
                    pixels[p + 3] = 255;
                }
            }
        }

        private static void RenderRadialGradient(
            byte[] pixels,
            int stride,
            int size,
            Color[] palette,
            bool wrap)
        {
            int stops = palette.Length;
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float maxR =
                (float)Math.Sqrt(cx * cx + cy * cy);

            for (int y = 0; y < size; y++)
            {
                int row = y * stride;
                float dy = y - cy;

                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float t = (float)Math.Sqrt(dx * dx + dy * dy) /
                              maxR;

                    SamplePalette(palette, stops, t, wrap,
                                  out float r, out float g, out float b);

                    int p = row + x * 4;
                    pixels[p]     = (byte)b;
                    pixels[p + 1] = (byte)g;
                    pixels[p + 2] = (byte)r;
                    pixels[p + 3] = 255;
                }
            }
        }

        /// <summary>
        /// Maps t (0..1) onto the palette with smooth interpolation between
        /// stops. With wrap=true the last stop blends back to the first so
        /// the gradient is seamless; otherwise it clamps on the endpoints.
        /// </summary>
        private static void SamplePalette(
            Color[] palette,
            int stops,
            float t,
            bool wrap,
            out float r,
            out float g,
            out float b)
        {
            if (stops == 1)
            {
                r = palette[0].R;
                g = palette[0].G;
                b = palette[0].B;
                return;
            }

            // Position in "stop units": 0..stops when wrapping (each stop is
            // followed by an implicit blend back to stop 0), or 0..stops-1
            // when clamped at the ends.
            float pos = wrap
                ? t * stops
                : t * (stops - 1);

            int i0 = (int)Math.Floor(pos);
            float f = pos - i0;
            // Smoothstep easing removes banding at stop boundaries.
            f = f * f * (3f - 2f * f);

            if (wrap)
            {
                int i1 = (i0 + 1) % stops;
                i0 %= stops;
                if (i0 < 0) i0 += stops;
                Blend(palette[i0], palette[i1], f,
                      out r, out g, out b);
            }
            else
            {
                int i1 = Math.Min(i0 + 1, stops - 1);
                i0 = Math.Min(i0, stops - 1);
                if (i0 < 0) i0 = 0;
                Blend(palette[i0], palette[i1], f,
                      out r, out g, out b);
            }
        }

        private static void Blend(
            Color a,
            Color b,
            float t,
            out float r,
            out float g,
            out float bOut)
        {
            r = a.R + (b.R - a.R) * t;
            g = a.G + (b.G - a.G) * t;
            bOut = a.B + (b.B - a.B) * t;
        }

        // =========================================================
        // VALUE NOISE (deterministic, for organic blob edges)
        // =========================================================

        private static float Noise2(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x);
            int yi = (int)Math.Floor(y);
            float xf = x - xi;
            float yf = y - yi;

            // Smoothstep interpolation between lattice values.
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);

            float n00 = Hash(xi, yi, seed);
            float n10 = Hash(xi + 1, yi, seed);
            float n01 = Hash(xi, yi + 1, seed);
            float n11 = Hash(xi + 1, yi + 1, seed);

            return
                n00 + (n10 - n00) * u +
                (n01 - n00) * v +
                (n00 - n10 - n01 + n11) * u * v;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h =
                    (uint)(x * 374761393 +
                           y * 668265263 +
                           seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
