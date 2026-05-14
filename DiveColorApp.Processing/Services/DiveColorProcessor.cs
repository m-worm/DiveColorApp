using SkiaSharp;

namespace DiveColorApp.Processing.Services;

public static class DiveColorProcessor
{
    private const float ThresholdRatio = 2000f;
    private const float MinAvgRed      = 60f;
    private const int   MaxHueShift    = 120;
    private const float BlueMagicValue = 1.2f;
    private const int   AnalysisSize   = 256;

    public static SKBitmap Process(SKBitmap source, float strength)
    {
        using var thumb = CreateThumb(source);
        var px = thumb.Pixels;
        int n = AnalysisSize * AnalysisSize;

        double sumR = 0, sumG = 0, sumB = 0;
        foreach (var c in px) { sumR += c.Red; sumG += c.Green; sumB += c.Blue; }
        float avgR = (float)(sumR / n);
        float avgG = (float)(sumG / n);
        float avgB = (float)(sumB / n);

        int hueShift = 0;
        float shiftedAvgR = avgR;
        while (shiftedAvgR < MinAvgRed)
        {
            (float sr, float sg, float sb) = HueShiftRed(avgR, avgG, avgB, hueShift);
            shiftedAvgR = sr + sg + sb;
            hueShift++;
            if (hueShift > MaxHueShift) { shiftedAvgR = MinAvgRed; break; }
        }

        int[] histR = new int[256];
        int[] histG = new int[256];
        int[] histB = new int[256];

        foreach (var c in px)
        {
            (float sr, float sg, float sb) = HueShiftRed(c.Red, c.Green, c.Blue, hueShift);
            int newRed = Math.Clamp((int)MathF.Round(sr + sg + sb), 0, 255);
            histR[newRed]++;
            histG[c.Green]++;
            histB[c.Blue]++;
        }

        float threshold = n / ThresholdRatio;
        var (adjRL, adjRH) = NormalizingInterval(histR, threshold);
        var (adjGL, adjGH) = NormalizingInterval(histG, threshold);
        var (adjBL, adjBH) = NormalizingInterval(histB, threshold);

        float[] filter = BuildFilter(hueShift, adjRL, adjRH, adjGL, adjGH, adjBL, adjBH);

        return ApplyFilter(source, filter, strength / 100f);
    }

    private static (float r, float g, float b) HueShiftRed(float r, float g, float b, int h)
    {
        float U = MathF.Cos(h * MathF.PI / 180f);
        float W = MathF.Sin(h * MathF.PI / 180f);
        return (
            (0.299f + 0.701f * U + 0.168f * W) * r,
            (0.587f - 0.587f * U + 0.330f * W) * g,
            (0.114f - 0.114f * U - 0.497f * W) * b
        );
    }

    private static (int low, int high) NormalizingInterval(int[] hist, float threshold)
    {
        var sparse = new List<int>(64) { 0 };
        for (int i = 0; i < 256; i++)
            if (hist[i] < threshold)
                sparse.Add(i);
        sparse.Add(255);

        int low = 0, high = 255, maxDist = 0;
        for (int i = 1; i < sparse.Count; i++)
        {
            int dist = sparse[i] - sparse[i - 1];
            if (dist > maxDist) { maxDist = dist; low = sparse[i - 1]; high = sparse[i]; }
        }
        if (high <= low) high = low + 1;
        return (low, high);
    }

    private static float[] BuildFilter(int hueShift,
        int adjRL, int adjRH, int adjGL, int adjGH, int adjBL, int adjBH)
    {
        float redGain   = 256f / (adjRH - adjRL);
        float greenGain = 256f / (adjGH - adjGL);
        float blueGain  = 256f / (adjBH - adjBL);

        float redOffset   = (-adjRL / 256f) * redGain;
        float greenOffset = (-adjGL / 256f) * greenGain;
        float blueOffset  = (-adjBL / 256f) * blueGain;

        (float sR, float sG, float sB) = HueShiftRed(1f, 1f, 1f, hueShift);

        float adjRed      = sR * redGain;
        float adjRedGreen = sG * redGain;
        float adjRedBlue  = sB * redGain * BlueMagicValue;

        return
        [
            adjRed, adjRedGreen, adjRedBlue, 0f, redOffset,
            0f, greenGain, 0f, 0f, greenOffset,
            0f, 0f, blueGain, 0f, blueOffset,
            0f, 0f, 0f, 1f, 0f,
        ];
    }

    private static SKBitmap ApplyFilter(SKBitmap src, float[] f, float strength)
    {
        var srcPx = src.Pixels;
        var dstPx = new SKColor[srcPx.Length];

        Parallel.For(0, srcPx.Length, i =>
        {
            float r = srcPx[i].Red;
            float g = srcPx[i].Green;
            float b = srcPx[i].Blue;

            float newR = r * f[0]  + g * f[1]  + b * f[2]  + f[4]  * 255f;
            float newG = g * f[6]                            + f[9]  * 255f;
            float newB = b * f[12]                           + f[14] * 255f;

            newR = r + (newR - r) * strength;
            newG = g + (newG - g) * strength;
            newB = b + (newB - b) * strength;

            dstPx[i] = new SKColor(
                (byte)Math.Clamp(newR, 0f, 255f),
                (byte)Math.Clamp(newG, 0f, 255f),
                (byte)Math.Clamp(newB, 0f, 255f),
                srcPx[i].Alpha);
        });

        var dst = new SKBitmap(src.Width, src.Height, src.ColorType, src.AlphaType);
        dst.Pixels = dstPx;
        return dst;
    }

    private static SKBitmap CreateThumb(SKBitmap src)
    {
        var dst = new SKBitmap(AnalysisSize, AnalysisSize, src.ColorType, src.AlphaType);
        using var canvas = new SKCanvas(dst);
        using var paint  = new SKPaint { IsAntialias = true };
        canvas.DrawBitmap(src, SKRect.Create(AnalysisSize, AnalysisSize), paint);
        return dst;
    }
}
