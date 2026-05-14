using DiveColorApp.Processing.Services;
using SkiaSharp;
using Xunit;

namespace DiveColorApp.Tests;

public class DiveColorProcessorTests
{
    private static SKBitmap CreateUnderwaterBitmap(int w = 128, int h = 128)
    {
        // Simulate underwater: red-deficient, blue-heavy
        var bmp = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Opaque);
        var pixels = new SKColor[w * h];
        var rng = new Random(42);
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new SKColor(
                (byte)(20 + rng.Next(30)),   // low red
                (byte)(80 + rng.Next(60)),   // medium green
                (byte)(160 + rng.Next(60)),  // high blue
                255);
        bmp.Pixels = pixels;
        return bmp;
    }

    [Fact]
    public void Process_PreservesImageDimensions()
    {
        using var src    = CreateUnderwaterBitmap(200, 150);
        using var result = DiveColorProcessor.Process(src, 100f);

        Assert.Equal(200, result.Width);
        Assert.Equal(150, result.Height);
    }

    [Fact]
    public void Process_FullStrength_IncreasesAverageRed()
    {
        using var src    = CreateUnderwaterBitmap();
        float srcAvgR    = src.Pixels.Average(c => (float)c.Red);
        using var result = DiveColorProcessor.Process(src, 100f);
        float dstAvgR    = result.Pixels.Average(c => (float)c.Red);

        Assert.True(dstAvgR > srcAvgR, $"Red should increase: before={srcAvgR:F1} after={dstAvgR:F1}");
    }

    [Fact]
    public void Process_ZeroStrength_NearlyIdentity()
    {
        using var src    = CreateUnderwaterBitmap();
        using var result = DiveColorProcessor.Process(src, 0f);

        var srcPx = src.Pixels;
        var dstPx = result.Pixels;
        for (int i = 0; i < srcPx.Length; i++)
        {
            Assert.InRange(dstPx[i].Red,   srcPx[i].Red   - 1, srcPx[i].Red   + 1);
            Assert.InRange(dstPx[i].Green, srcPx[i].Green - 1, srcPx[i].Green + 1);
            Assert.InRange(dstPx[i].Blue,  srcPx[i].Blue  - 1, srcPx[i].Blue  + 1);
        }
    }

    [Fact]
    public void Process_AllPixelsInValidRange()
    {
        using var src    = CreateUnderwaterBitmap();
        using var result = DiveColorProcessor.Process(src, 100f);

        foreach (var c in result.Pixels)
        {
            Assert.InRange(c.Red,   0, 255);
            Assert.InRange(c.Green, 0, 255);
            Assert.InRange(c.Blue,  0, 255);
        }
    }

    [Fact]
    public void Process_HalfStrength_IntermediateResult()
    {
        using var src     = CreateUnderwaterBitmap();
        using var full    = DiveColorProcessor.Process(src, 100f);
        using var half    = DiveColorProcessor.Process(src, 50f);

        float srcR  = src.Pixels.Average(c => (float)c.Red);
        float fullR = full.Pixels.Average(c => (float)c.Red);
        float halfR = half.Pixels.Average(c => (float)c.Red);

        Assert.True(halfR > srcR  || Math.Abs(halfR - srcR) < 5f);
        Assert.True(halfR <= fullR || Math.Abs(halfR - fullR) < 5f);
    }
}
