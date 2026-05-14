namespace DiveColorApp.Processing.Models;

public class ProcessingPreset
{
    public string Name    { get; set; } = "New Preset";
    public int    Version { get; set; } = 1;

    public ProcessingPresetSection<ProcessingSnapshotDto> Processing { get; set; } = new(new());
    public ProcessingPresetSection<DiveColorSnapshotDto>  DiveColor  { get; set; } = new(new()) { Enabled = true };
}

public class ProcessingPresetSection<T> where T : class, new()
{
    public bool Enabled { get; set; } = false;
    public T    Values  { get; set; }
    public ProcessingPresetSection(T values) => Values = values;
    public ProcessingPresetSection() => Values = new T();
}

public class ProcessingSnapshotDto
{
    public float RedRecovery    { get; set; } = 0f;
    public float BlueReduction  { get; set; } = 0f;
    public float GreenReduction { get; set; } = 0f;
    public float Depth          { get; set; } = 5f;
    public float Dehaze         { get; set; } = 0f;
    public float Exposure       { get; set; } = 0f;
    public float Contrast       { get; set; } = 0f;
    public float Highlights     { get; set; } = 0f;
    public float Shadows        { get; set; } = 0f;
    public float Temperature    { get; set; } = 0f;
    public float Tint           { get; set; } = 0f;
    public float Saturation     { get; set; } = 0f;
    public float Vibrance       { get; set; } = 0f;
    public float Sharpness      { get; set; } = 0f;
    public float NoiseReduction { get; set; } = 0f;
}

public class DiveColorSnapshotDto
{
    public float Strength { get; set; } = 100f;
}
