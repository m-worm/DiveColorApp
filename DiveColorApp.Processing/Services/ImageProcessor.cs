using SkiaSharp;
using DiveColorApp.Processing.Models;

namespace DiveColorApp.Processing.Services;

public static class ImageProcessor
{
    public static SKBitmap Process(SKBitmap source, ProcessingParameters p)
    {
        var result = source.Copy();
        ApplyPixelAdjustments(result, p);

        if (p.NoiseReduction > 0.5f)
        {
            var nr = ApplyGaussianBlur(result, p.NoiseReduction / 100f * 1.8f);
            result.Dispose(); result = nr;
        }

        if (p.Sharpness > 0.5f)
        {
            var sharp = ApplyUnsharpMask(result, p.Sharpness / 100f);
            result.Dispose(); result = sharp;
        }

        if (p.Dehaze > 0.5f)
        {
            var dehazed = ApplyDehaze(result, p.Dehaze / 100f);
            result.Dispose(); result = dehazed;
        }

        return result;
    }

    public static SKBitmap CreatePreview(SKBitmap src, int maxDim = 1920)
    {
        if (src.Width <= maxDim && src.Height <= maxDim)
            return src.Copy();

        float scale = Math.Min((float)maxDim / src.Width, (float)maxDim / src.Height);
        int w = (int)(src.Width  * scale);
        int h = (int)(src.Height * scale);

        var dst = new SKBitmap(w, h, src.ColorType, src.AlphaType);
        using var canvas = new SKCanvas(dst);
        using var paint  = new SKPaint { IsAntialias = true };
        canvas.DrawBitmap(src, SKRect.Create(w, h), paint);
        return dst;
    }

    public static ProcessingParameters AutoAnalyze(SKBitmap bitmap)
    {
        long rSum = 0, gSum = 0, bSum = 0;
        int  count = 0;
        int  step  = Math.Max(1, bitmap.Width * bitmap.Height / 20_000);
        var  pixels = bitmap.Pixels;

        for (int i = 0; i < pixels.Length; i += step)
        {
            rSum += pixels[i].Red;
            gSum += pixels[i].Green;
            bSum += pixels[i].Blue;
            count++;
        }

        float avgR = rSum / (float)(count * 255);
        float avgG = gSum / (float)(count * 255);
        float avgB = bSum / (float)(count * 255);
        float avgL = 0.299f * avgR + 0.587f * avgG + 0.114f * avgB;

        float avgGB     = (avgG + avgB) * 0.5f;
        float redDeficit = Math.Max(0f, avgGB - avgR);

        float bgDiff   = Math.Max(0f, avgB - avgG);
        float grDiff   = Math.Max(0f, avgG - avgR);
        float estDepth = Math.Clamp(bgDiff * 18f + grDiff * 10f, 0f, 20f);

        var p = new ProcessingParameters { Depth = estDepth };

        p.RedRecovery = Math.Clamp(redDeficit * 90f, 0f, 55f);

        if (avgB > avgG * 1.15f)
            p.BlueReduction = Math.Clamp((avgB - avgG) * 80f, 0f, 28f);

        if (avgG > avgB * 1.10f)
            p.GreenReduction = Math.Clamp((avgG - avgB) * 60f, 0f, 22f);

        if (avgL < 0.30f)
            p.Exposure = Math.Clamp((0.42f - avgL) * 2.2f, 0f, 1.2f);
        else if (avgL > 0.72f)
            p.Exposure = Math.Clamp(-(avgL - 0.65f) * 1.8f, -0.8f, 0f);

        p.Temperature = Math.Clamp(redDeficit * 45f, 0f, 40f);
        p.Contrast    = Math.Clamp(15f + redDeficit * 20f, 10f, 35f);
        p.Shadows     = 10f;
        p.Highlights  = -6f;
        p.Saturation  = 18f;
        p.Vibrance    = 18f;
        p.Sharpness   = 25f;
        p.Dehaze      = Math.Clamp(redDeficit * 40f, 0f, 38f);

        return p;
    }

    private static void ApplyPixelAdjustments(SKBitmap bitmap, ProcessingParameters p)
    {
        var pixels = bitmap.Pixels;

        // Parallel per-pixel processing — each index is independent
        Parallel.For(0, pixels.Length, i =>
        {
            var c = pixels[i];
            float r = c.Red   / 255f;
            float g = c.Green / 255f;
            float b = c.Blue  / 255f;

            if (p.RedRecovery > 0f)
            {
                float avgGB    = (g + b) * 0.5f;
                float gap      = Math.Max(0f, avgGB - r);
                float depthScale = 1f + p.Depth / 80f;
                float boost    = gap * (p.RedRecovery / 100f) * 0.55f * depthScale;
                r = Math.Min(avgGB * 0.97f, r + boost);
            }

            if (p.BlueReduction > 0f)
                b = b * (1f - p.BlueReduction / 100f * 0.45f);

            if (p.GreenReduction > 0f)
                g = g * (1f - p.GreenReduction / 100f * 0.30f);

            if (p.Temperature != 0f)
            {
                float t = p.Temperature / 100f;
                r = Math.Clamp(r + t * 0.15f, 0f, 1f);
                b = Math.Clamp(b - t * 0.15f, 0f, 1f);
            }

            if (p.Tint != 0f)
                g = Math.Clamp(g - p.Tint / 100f * 0.08f, 0f, 1f);

            if (p.Exposure != 0f)
            {
                float f = MathF.Pow(2f, p.Exposure);
                r *= f; g *= f; b *= f;
            }

            if (p.Contrast != 0f)
            {
                float cf = (259f * (p.Contrast + 255f)) / (255f * (259f - p.Contrast));
                r = Math.Clamp(cf * (r - 0.5f) + 0.5f, 0f, 1f);
                g = Math.Clamp(cf * (g - 0.5f) + 0.5f, 0f, 1f);
                b = Math.Clamp(cf * (b - 0.5f) + 0.5f, 0f, 1f);
            }

            float lum = 0.299f * r + 0.587f * g + 0.114f * b;

            if (p.Highlights != 0f)
            {
                float mask = lum * lum;
                float adj  = -p.Highlights / 100f * 0.25f * mask;
                r = Math.Clamp(r + adj, 0f, 1f);
                g = Math.Clamp(g + adj, 0f, 1f);
                b = Math.Clamp(b + adj, 0f, 1f);
            }

            if (p.Shadows != 0f)
            {
                float mask = (1f - lum) * (1f - lum);
                float adj  = p.Shadows / 100f * 0.25f * mask;
                r = Math.Clamp(r + adj, 0f, 1f);
                g = Math.Clamp(g + adj, 0f, 1f);
                b = Math.Clamp(b + adj, 0f, 1f);
            }

            if (p.Saturation != 0f || p.Vibrance != 0f)
            {
                RgbToHsl(r, g, b, out float h, out float s, out float l);

                if (p.Saturation != 0f)
                    s = Math.Clamp(s + p.Saturation / 100f * 0.50f, 0f, 1f);

                if (p.Vibrance != 0f)
                    s = Math.Clamp(s + p.Vibrance / 100f * (1f - s) * 0.50f, 0f, 1f);

                HslToRgb(h, s, l, out r, out g, out b);
            }

            r = Math.Clamp(r, 0f, 1f);
            g = Math.Clamp(g, 0f, 1f);
            b = Math.Clamp(b, 0f, 1f);

            pixels[i] = new SKColor((byte)(r * 255), (byte)(g * 255), (byte)(b * 255), c.Alpha);
        });

        bitmap.Pixels = pixels;
    }

    private static SKBitmap ApplyGaussianBlur(SKBitmap src, float sigma)
    {
        var dst = new SKBitmap(src.Width, src.Height, src.ColorType, src.AlphaType);
        using var canvas = new SKCanvas(dst);
        using var paint  = new SKPaint();
        paint.ImageFilter = SKImageFilter.CreateBlur(sigma, sigma);
        canvas.DrawBitmap(src, 0, 0, paint);
        return dst;
    }

    private static SKBitmap ApplyUnsharpMask(SKBitmap src, float amount)
    {
        using var blurred = ApplyGaussianBlur(src, 1.5f);
        var  dst   = new SKBitmap(src.Width, src.Height);
        var  srcPx = src.Pixels;
        var  blPx  = blurred.Pixels;
        var  dstPx = new SKColor[srcPx.Length];
        float str  = amount * 1.4f;

        Parallel.For(0, srcPx.Length, i =>
        {
            var s = srcPx[i]; var bl = blPx[i];
            int rv = (int)Math.Clamp(s.Red   + str * (s.Red   - bl.Red),   0, 255);
            int gv = (int)Math.Clamp(s.Green + str * (s.Green - bl.Green), 0, 255);
            int bv = (int)Math.Clamp(s.Blue  + str * (s.Blue  - bl.Blue),  0, 255);
            dstPx[i] = new SKColor((byte)rv, (byte)gv, (byte)bv, s.Alpha);
        });

        dst.Pixels = dstPx;
        return dst;
    }

    private static SKBitmap ApplyDehaze(SKBitmap src, float amount)
    {
        float veil = amount * 0.18f;
        var srcPx = src.Pixels;
        var dstPx = new SKColor[srcPx.Length];

        Parallel.For(0, srcPx.Length, i =>
        {
            var c = srcPx[i];
            float r = Math.Clamp((c.Red   / 255f - veil) / (1f - veil), 0f, 1f);
            float g = Math.Clamp((c.Green / 255f - veil) / (1f - veil), 0f, 1f);
            float b = Math.Clamp((c.Blue  / 255f - veil) / (1f - veil), 0f, 1f);
            dstPx[i] = new SKColor((byte)(r * 255), (byte)(g * 255), (byte)(b * 255), c.Alpha);
        });

        var dst = src.Copy();
        dst.Pixels = dstPx;
        return dst;
    }

    internal static void RgbToHsl(float r, float g, float b,
                                   out float h, out float s, out float l)
    {
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float d   = max - min;
        l = (max + min) * 0.5f;
        if (d < 1e-6f) { h = 0; s = 0; return; }
        s = d / (1f - Math.Abs(2f * l - 1f));
        if      (max == r) h = ((g - b) / d % 6f + 6f) % 6f;
        else if (max == g) h = (b - r) / d + 2f;
        else               h = (r - g) / d + 4f;
        h /= 6f;
    }

    internal static void HslToRgb(float h, float s, float l,
                                   out float r, out float g, out float b)
    {
        if (s < 1e-6f) { r = g = b = l; return; }
        float c = (1f - Math.Abs(2f * l - 1f)) * s;
        float x = c * (1f - Math.Abs((h * 6f) % 2f - 1f));
        float m = l - c * 0.5f;
        int   sec = (int)(h * 6f) % 6;
        (r, g, b) = sec switch
        {
            0 => (c, x, 0f), 1 => (x, c, 0f), 2 => (0f, c, x),
            3 => (0f, x, c), 4 => (x, 0f, c), _ => (c, 0f, x),
        };
        r += m; g += m; b += m;
    }
}
