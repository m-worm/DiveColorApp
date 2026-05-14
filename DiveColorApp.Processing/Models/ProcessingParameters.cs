using CommunityToolkit.Mvvm.ComponentModel;

namespace DiveColorApp.Processing.Models;

public partial class ProcessingParameters : ObservableObject
{
    // ── Underwater-specific ──────────────────────────────────────────────
    [ObservableProperty] private float _redRecovery    = 0f;   // 0–100
    [ObservableProperty] private float _blueReduction  = 0f;   // 0–100
    [ObservableProperty] private float _greenReduction = 0f;   // 0–100
    [ObservableProperty] private float _depth          = 5f;   // 0–40 m
    [ObservableProperty] private float _dehaze         = 0f;   // 0–100

    // ── Tone ────────────────────────────────────────────────────────────
    [ObservableProperty] private float _exposure    = 0f;   // -2 – +2 EV
    [ObservableProperty] private float _contrast    = 0f;   // -100 – 100
    [ObservableProperty] private float _highlights  = 0f;   // -100 – 100
    [ObservableProperty] private float _shadows     = 0f;   // -100 – 100

    // ── Color ────────────────────────────────────────────────────────────
    [ObservableProperty] private float _temperature = 0f;   // -100 – 100
    [ObservableProperty] private float _tint        = 0f;   // -100 – 100
    [ObservableProperty] private float _saturation  = 0f;   // -100 – 100
    [ObservableProperty] private float _vibrance    = 0f;   // -100 – 100

    // ── Detail ──────────────────────────────────────────────────────────
    [ObservableProperty] private float _sharpness      = 0f;  // 0–100
    [ObservableProperty] private float _noiseReduction = 0f;  // 0–100

    public ProcessingParameters Clone() => new()
    {
        RedRecovery    = RedRecovery,
        BlueReduction  = BlueReduction,
        GreenReduction = GreenReduction,
        Depth          = Depth,
        Dehaze         = Dehaze,
        Exposure       = Exposure,
        Contrast       = Contrast,
        Highlights     = Highlights,
        Shadows        = Shadows,
        Temperature    = Temperature,
        Tint           = Tint,
        Saturation     = Saturation,
        Vibrance       = Vibrance,
        Sharpness      = Sharpness,
        NoiseReduction = NoiseReduction,
    };

    public void Reset()
    {
        RedRecovery = BlueReduction = GreenReduction = Dehaze = 0;
        Depth = 5;
        Exposure = Contrast = Highlights = Shadows = 0;
        Temperature = Tint = Saturation = Vibrance = 0;
        Sharpness = NoiseReduction = 0;
    }

    public void CopyFrom(ProcessingParameters other)
    {
        RedRecovery    = other.RedRecovery;
        BlueReduction  = other.BlueReduction;
        GreenReduction = other.GreenReduction;
        Depth          = other.Depth;
        Dehaze         = other.Dehaze;
        Exposure       = other.Exposure;
        Contrast       = other.Contrast;
        Highlights     = other.Highlights;
        Shadows        = other.Shadows;
        Temperature    = other.Temperature;
        Tint           = other.Tint;
        Saturation     = other.Saturation;
        Vibrance       = other.Vibrance;
        Sharpness      = other.Sharpness;
        NoiseReduction = other.NoiseReduction;
    }
}
