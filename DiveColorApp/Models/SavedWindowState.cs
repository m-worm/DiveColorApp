namespace DiveColorApp.Models;

public class SavedWindowState
{
    public double  X          { get; set; } = double.NaN;
    public double  Y          { get; set; } = double.NaN;
    public double  Width      { get; set; } = 1280;
    public double  Height     { get; set; } = 800;
    public bool    IsMaximized { get; set; } = false;
}
