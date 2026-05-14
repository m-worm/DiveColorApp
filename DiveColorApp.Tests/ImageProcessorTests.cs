using DiveColorApp.Processing.Models;
using DiveColorApp.Processing.Services;
using SkiaSharp;
using Xunit;

namespace DiveColorApp.Tests;

public class ImageProcessorTests
{
    private static SKBitmap CreateTestBitmap(int w = 64, int h = 64, byte r = 50, byte g = 130, byte b = 200)
    {
        var bmp = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Opaque);
        var pixels = new SKColor[w * h];
        Array.Fill(pixels, new SKColor(r, g, b, 255));
        bmp.Pixels = pixels;
        return bmp;
    }

    [Fact]
    public void Process_IdentityParameters_ReturnsNearlyUnchangedImage()
    {
        using var src = CreateTestBitmap(r: 80, g: 130, b: 180);
        var p = new ProcessingParameters();

        using var result = ImageProcessor.Process(src, p);

        Assert.Equal(src.Width,  result.Width);
        Assert.Equal(src.Height, result.Height);

        var srcPx = src.Pixels;
        var dstPx = result.Pixels;
        for (int i = 0; i < srcPx.Length; i++)
        {
            Assert.InRange(dstPx[i].Red,   srcPx[i].Red   - 2, srcPx[i].Red   + 2);
            Assert.InRange(dstPx[i].Green, srcPx[i].Green - 2, srcPx[i].Green + 2);
            Assert.InRange(dstPx[i].Blue,  srcPx[i].Blue  - 2, srcPx[i].Blue  + 2);
        }
    }

    [Fact]
    public void Process_RedRecovery_IncreasesRedChannel()
    {
        // Simulate blue-heavy underwater image
        using var src = CreateTestBitmap(r: 40, g: 120, b: 200);
        var p = new ProcessingParameters { RedRecovery = 80f, Depth = 10f };

        using var result = ImageProcessor.Process(src, p);

        float srcAvgR = src.Pixels.Average(c => (float)c.Red);
        float dstAvgR = result.Pixels.Average(c => (float)c.Red);
        Assert.True(dstAvgR > srcAvgR, $"Expected red channel increase: before={srcAvgR:F1} after={dstAvgR:F1}");
    }

    [Fact]
    public void Process_Exposure_BrightensDarkImage()
    {
        using var src = CreateTestBitmap(r: 60, g: 70, b: 80);
        var p = new ProcessingParameters { Exposure = 1.0f };

        using var result = ImageProcessor.Process(src, p);

        float srcLum = src.Pixels.Average(c => 0.299f * c.Red + 0.587f * c.Green + 0.114f * c.Blue);
        float dstLum = result.Pixels.Average(c => 0.299f * c.Red + 0.587f * c.Green + 0.114f * c.Blue);
        Assert.True(dstLum > srcLum, $"Expected brightness increase: before={srcLum:F1} after={dstLum:F1}");
    }

    [Fact]
    public void Process_Dehaze_DoesNotExceedBounds()
    {
        using var src = CreateTestBitmap(r: 200, g: 210, b: 220);
        var p = new ProcessingParameters { Dehaze = 80f };

        using var result = ImageProcessor.Process(src, p);

        foreach (var c in result.Pixels)
        {
            Assert.InRange(c.Red,   0, 255);
            Assert.InRange(c.Green, 0, 255);
            Assert.InRange(c.Blue,  0, 255);
        }
    }

    [Fact]
    public void Process_Sharpness_PreservesImageSize()
    {
        using var src = CreateTestBitmap(w: 128, h: 96);
        var p = new ProcessingParameters { Sharpness = 75f };

        using var result = ImageProcessor.Process(src, p);

        Assert.Equal(128, result.Width);
        Assert.Equal(96,  result.Height);
    }

    [Fact]
    public void CreatePreview_LargeImage_ScalesDown()
    {
        using var src = CreateTestBitmap(w: 4000, h: 3000);
        using var preview = ImageProcessor.CreatePreview(src, 1920);

        Assert.True(preview.Width  <= 1920);
        Assert.True(preview.Height <= 1920);
        Assert.Equal(4.0 / 3.0, (double)preview.Width / preview.Height, precision: 1);
    }

    [Fact]
    public void CreatePreview_SmallImage_ReturnsCopy()
    {
        using var src = CreateTestBitmap(w: 800, h: 600);
        using var preview = ImageProcessor.CreatePreview(src, 1920);

        Assert.Equal(800, preview.Width);
        Assert.Equal(600, preview.Height);
    }

    [Fact]
    public void AutoAnalyze_BlueHeavyImage_SuggestsRedRecovery()
    {
        using var bmp = CreateTestBitmap(r: 30, g: 100, b: 200);
        var p = ImageProcessor.AutoAnalyze(bmp);

        Assert.True(p.RedRecovery > 0f, $"Expected RedRecovery > 0, got {p.RedRecovery}");
    }

    [Fact]
    public void AutoAnalyze_BalancedImage_LowRedRecovery()
    {
        using var bmp = CreateTestBitmap(r: 128, g: 128, b: 128);
        var p = ImageProcessor.AutoAnalyze(bmp);

        Assert.True(p.RedRecovery < 20f, $"Expected low RedRecovery for neutral image, got {p.RedRecovery}");
    }
}
