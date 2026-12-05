using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WizardControl.Services
{
    /// <summary>
    /// Per-pixel and spatial image filters applied to generated artwork.
    /// All ranges are the friendly -100..100 / 0..100 slider values used by the
    /// ImageBoxSurface editor; 0 means "no change".
    /// </summary>
    public static class ImageFilters
    {
        /// <summary>
        /// Returns a new bitmap with the requested adjustments applied.
        /// Order: brightness/contrast/saturation per pixel, then box blur,
        /// then sharpen — so blur softens first and sharpen works on the
        /// result.
        /// </summary>
        /// <param name="source">Image to filter. Not modified or disposed.</param>
        /// <param name="brightness">-100..100. Positive lightens, negative darkens.</param>
        /// <param name="contrast">-100..100. 0 = unchanged.</param>
        /// <param name="saturation">-100..100. -100 = grayscale, 0 = unchanged,
        /// 100 = double saturation.</param>
        /// <param name="sharpness">0..100. Higher = stronger edge enhance.</param>
        /// <param name="blur">0..100. Maps to a box-blur radius of 0..10 px.</param>
        public static Bitmap Apply(
            Bitmap source,
            int brightness,
            int contrast,
            int saturation,
            int sharpness,
            int blur)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            int w = source.Width;
            int h = source.Height;

            Bitmap result =
                new Bitmap(w, h, PixelFormat.Format32bppArgb);

            BitmapData srcData =
                source.LockBits(
                    new Rectangle(0, 0, w, h),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);
            BitmapData dstData =
                result.LockBits(
                    new Rectangle(0, 0, w, h),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format32bppArgb);

            try
            {
                int stride = srcData.Stride;
                byte[] bufA = new byte[stride * h];
                byte[] bufB = new byte[stride * h];

                Marshal.Copy(srcData.Scan0, bufA, 0, bufA.Length);

                bool colorChanged =
                    brightness != 0 || contrast != 0 || saturation != 0;

                if (colorChanged)
                {
                    ColorPass(
                        bufA, bufB, w, h, stride,
                        brightness, contrast, saturation);
                    Swap(ref bufA, ref bufB);
                }

                int radius = (int)Math.Round(blur * 0.10);
                if (radius > 0)
                {
                    BoxBlur(bufA, bufB, w, h, stride, radius, true);
                    BoxBlur(bufB, bufA, w, h, stride, radius, false);
                }

                if (sharpness > 0)
                {
                    Sharpen(
                        bufA, bufB, w, h, stride,
                        sharpness / 100f * 0.9f);
                    Swap(ref bufA, ref bufB);
                }

                Marshal.Copy(bufA, 0, dstData.Scan0, bufA.Length);
            }
            finally
            {
                source.UnlockBits(srcData);
                result.UnlockBits(dstData);
            }

            return result;
        }

        // =========================================================
        // COLOR PASS (brightness / contrast / saturation)
        // =========================================================

        private static void ColorPass(
            byte[] src,
            byte[] dst,
            int w,
            int h,
            int stride,
            int brightness,
            int contrast,
            int saturation)
        {
            float bright = brightness * 2.55f;
            float cf = 1f + contrast / 100f;
            float sf = 1f + saturation / 100f;

            for (int y = 0; y < h; y++)
            {
                int row = y * stride;

                for (int x = 0; x < w; x++)
                {
                    int p = row + x * 4;

                    float b = src[p];
                    float g = src[p + 1];
                    float r = src[p + 2];

                    // Contrast around mid-grey, then brightness offset.
                    r = (r - 128f) * cf + 128f + bright;
                    g = (g - 128f) * cf + 128f + bright;
                    b = (b - 128f) * cf + 128f + bright;

                    // Saturation: scale each channel's distance from luma.
                    float luma =
                        r * 0.299f + g * 0.587f + b * 0.114f;
                    r = luma + (r - luma) * sf;
                    g = luma + (g - luma) * sf;
                    b = luma + (b - luma) * sf;

                    dst[p]     = ClampByte(b);
                    dst[p + 1] = ClampByte(g);
                    dst[p + 2] = ClampByte(r);
                    dst[p + 3] = src[p + 3];
                }
            }
        }

        // =========================================================
        // BOX BLUR (separable, sliding window)
        // =========================================================

        private static void BoxBlur(
            byte[] src,
            byte[] dst,
            int w,
            int h,
            int stride,
            int radius,
            bool horizontal)
        {
            if (horizontal)
            {
                for (int y = 0; y < h; y++)
                {
                    int row = y * stride;
                    int[] sum = new int[3];

                    int hi0 = Math.Min(w - 1, radius);
                    for (int i = 0; i <= hi0; i++)
                    {
                        Accumulate(src, row + i * 4, sum, 1);
                    }

                    for (int x = 0; x < w; x++)
                    {
                        int count =
                            Math.Min(w - 1, x + radius) -
                            Math.Max(0, x - radius) + 1;

                        int p = row + x * 4;
                        dst[p]     = (byte)(sum[0] / count);
                        dst[p + 1] = (byte)(sum[1] / count);
                        dst[p + 2] = (byte)(sum[2] / count);
                        dst[p + 3] = src[p + 3];

                        if (x - radius >= 0)
                            Accumulate(src, row + (x - radius) * 4, sum, -1);
                        if (x + radius + 1 < w)
                            Accumulate(src, row + (x + radius + 1) * 4, sum, 1);
                    }
                }
            }
            else
            {
                // Row-major sweep: one running sum per column, slid down the
                // image a whole row at a time. Walking column by column made
                // every access a new cache line and dominated the cost of a
                // live filter change on a big picture.
                int[] sum = new int[w * 3];

                int bottom = Math.Min(h - 1, radius);
                for (int y = 0; y <= bottom; y++)
                {
                    int row = y * stride;
                    for (int x = 0, p = row; x < w; x++, p += 4)
                    {
                        sum[x * 3] += src[p];
                        sum[(x * 3) + 1] += src[p + 1];
                        sum[(x * 3) + 2] += src[p + 2];
                    }
                }

                for (int y = 0; y < h; y++)
                {
                    int row = y * stride;
                    int top = y - radius;
                    int low = y + radius;

                    int count =
                        Math.Min(h - 1, low) - Math.Max(0, top) + 1;

                    for (int x = 0, p = row; x < w; x++, p += 4)
                    {
                        dst[p]     = (byte)(sum[x * 3] / count);
                        dst[p + 1] = (byte)(sum[(x * 3) + 1] / count);
                        dst[p + 2] = (byte)(sum[(x * 3) + 2] / count);
                        dst[p + 3] = src[p + 3];
                    }

                    // Slide the window down one row.
                    if (top >= 0)
                    {
                        for (int x = 0, p = top * stride; x < w; x++, p += 4)
                        {
                            sum[x * 3] -= src[p];
                            sum[(x * 3) + 1] -= src[p + 1];
                            sum[(x * 3) + 2] -= src[p + 2];
                        }
                    }

                    if (low + 1 < h)
                    {
                        for (int x = 0, p = (low + 1) * stride; x < w; x++, p += 4)
                        {
                            sum[x * 3] += src[p];
                            sum[(x * 3) + 1] += src[p + 1];
                            sum[(x * 3) + 2] += src[p + 2];
                        }
                    }
                }
            }
        }

        private static void Accumulate(byte[] data, int p, int[] sum, int sign)
        {
            sum[0] += sign * data[p];
            sum[1] += sign * data[p + 1];
            sum[2] += sign * data[p + 2];
        }

        // =========================================================
        // SHARPEN (3x3 cross kernel)
        // =========================================================

        private static void Sharpen(
            byte[] src,
            byte[] dst,
            int w,
            int h,
            int stride,
            float amount)
        {
            float center = 1f + 4f * amount;

            // Copy borders straight through.
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int c = 0; c < 4; c++)
                {
                    dst[row + c] = src[row + c];
                    dst[row + (w - 1) * 4 + c] = src[row + (w - 1) * 4 + c];
                }
            }
            for (int x = 0; x < w; x++)
            {
                int p = x * 4;
                dst[p] = src[p]; dst[p + 1] = src[p + 1];
                dst[p + 2] = src[p + 2]; dst[p + 3] = src[p + 3];

                p = (h - 1) * stride + x * 4;
                dst[p] = src[p]; dst[p + 1] = src[p + 1];
                dst[p + 2] = src[p + 2]; dst[p + 3] = src[p + 3];
            }

            for (int y = 1; y < h - 1; y++)
            {
                int row = y * stride;

                for (int x = 1; x < w - 1; x++)
                {
                    int p = row + x * 4;
                    int up = p - stride;
                    int down = p + stride;
                    int left = p - 4;
                    int right = p + 4;

                    for (int c = 0; c < 3; c++)
                    {
                        float v =
                            src[p + c] * center -
                            amount * (src[up + c] + src[down + c] +
                                      src[left + c] + src[right + c]);
                        dst[p + c] = ClampByte(v);
                    }

                    dst[p + 3] = src[p + 3];
                }
            }
        }

        private static byte ClampByte(float v)
        {
            return (byte)Math.Clamp(v, 0f, 255f);
        }

        private static void Swap(ref byte[] a, ref byte[] b)
        {
            (a, b) = (b, a);
        }
    }
}
