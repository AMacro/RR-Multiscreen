namespace Multiscreen.Settings;

public class DisplaySettings : ICloneable<DisplaySettings>
{
    public enum DisplayModes
    {
        Disabled,
        Main,
        ExtraWindows,
        /*Map,
        CTC*/
    }

    private string bgColour = "#000000";

    public string Name = "None";
    public string DeviceId = "";
    public DisplayModes Mode = DisplayModes.Disabled;
    public float Scale = 1f;
    public bool AllowWindows = true;

    public bool SolidBg = false;
    public string BgColour
    {
        get
        {
            return bgColour.StartsWith("#") ? bgColour : "#" + bgColour;
        }
        set
        {
            bgColour = value?.TrimStart('#') ?? "000000";
        }
    }

    public DisplaySettings Clone()
    {
        return new DisplaySettings
        {
            Name = Name,
            DeviceId = DeviceId,
            Mode = Mode,
            Scale = Scale,
            SolidBg = SolidBg,
            BgColour = BgColour,
            AllowWindows = AllowWindows
        };
    }

    public override string ToString()
    {
        return $"{{Name: {Name} DeviceId: {DeviceId} Mode: {Mode} Scale: {Scale} SolidBg: {SolidBg} BgColour: {BgColour} AllowWindows: {AllowWindows}}}";
    }
}
