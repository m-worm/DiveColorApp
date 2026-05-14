using System.Text.Json;
using System.Text.Json.Serialization;
using DiveColorApp.Processing.Models;

namespace DiveColorApp.Processing.Services;

public static class PresetSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static async Task SaveAsync(ProcessingPreset preset, string path)
    {
        await using var stream = File.OpenWrite(path);
        stream.SetLength(0);
        await JsonSerializer.SerializeAsync(stream, preset, JsonOptions).ConfigureAwait(false);
    }

    public static async Task SaveAsync(ProcessingPreset preset, Stream stream)
    {
        await JsonSerializer.SerializeAsync(stream, preset, JsonOptions).ConfigureAwait(false);
    }

    public static async Task<ProcessingPreset> LoadAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        var preset = await JsonSerializer.DeserializeAsync<ProcessingPreset>(stream, JsonOptions).ConfigureAwait(false);
        return preset ?? new ProcessingPreset();
    }

    public static async Task<ProcessingPreset> LoadAsync(Stream stream)
    {
        var preset = await JsonSerializer.DeserializeAsync<ProcessingPreset>(stream, JsonOptions).ConfigureAwait(false);
        return preset ?? new ProcessingPreset();
    }

    public static ProcessingPreset BuildFromParameters(
        ProcessingParameters processing,
        float diveColorStrength, bool diveColorEnabled,
        string name = "My Preset")
    {
        return new ProcessingPreset
        {
            Name = name,
            Processing = new ProcessingPresetSection<ProcessingSnapshotDto>(new ProcessingSnapshotDto
            {
                RedRecovery    = processing.RedRecovery,
                BlueReduction  = processing.BlueReduction,
                GreenReduction = processing.GreenReduction,
                Depth          = processing.Depth,
                Dehaze         = processing.Dehaze,
                Exposure       = processing.Exposure,
                Contrast       = processing.Contrast,
                Highlights     = processing.Highlights,
                Shadows        = processing.Shadows,
                Temperature    = processing.Temperature,
                Tint           = processing.Tint,
                Saturation     = processing.Saturation,
                Vibrance       = processing.Vibrance,
                Sharpness      = processing.Sharpness,
                NoiseReduction = processing.NoiseReduction,
            }) { Enabled = true },
            DiveColor = new ProcessingPresetSection<DiveColorSnapshotDto>(new DiveColorSnapshotDto
            {
                Strength = diveColorStrength,
            }) { Enabled = diveColorEnabled },
        };
    }

    public static void ApplyToParameters(
        ProcessingPreset preset,
        ProcessingParameters processing,
        out float diveColorStrength, out bool diveColorEnabled)
    {
        var p = preset.Processing.Values;
        processing.RedRecovery    = p.RedRecovery;
        processing.BlueReduction  = p.BlueReduction;
        processing.GreenReduction = p.GreenReduction;
        processing.Depth          = p.Depth;
        processing.Dehaze         = p.Dehaze;
        processing.Exposure       = p.Exposure;
        processing.Contrast       = p.Contrast;
        processing.Highlights     = p.Highlights;
        processing.Shadows        = p.Shadows;
        processing.Temperature    = p.Temperature;
        processing.Tint           = p.Tint;
        processing.Saturation     = p.Saturation;
        processing.Vibrance       = p.Vibrance;
        processing.Sharpness      = p.Sharpness;
        processing.NoiseReduction = p.NoiseReduction;

        diveColorStrength = preset.DiveColor.Values.Strength;
        diveColorEnabled  = preset.DiveColor.Enabled;
    }
}
