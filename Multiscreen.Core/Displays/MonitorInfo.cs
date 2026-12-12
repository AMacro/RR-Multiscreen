using System.Runtime.InteropServices;

namespace Multiscreen.Displays;
internal class MonitorInfo
{
    public string Name { get; set; }            // This is the device name (e.g. \\.\DISPLAY1)
    public string FriendlyName { get; set; }    // User-friendly display name
    public string DeviceID { get; set; }        // Hardware identifier from EnumDisplayDevices
    public ulong Handle { get; set; }           // Handle to the display device (common across Windows and Unity)
    public bool IsPrimary { get; set; }         // Is system primary monitor
    public RECT Bounds { get; set; }            // Bounds of the display in screen coordinates, can be negative when arranged left or above the system primary monitor
    public RECT NormalisedBounds { get; set; }  // Bounds of the display in screen coordinates, normalised so all values are positive
}

[StructLayout(LayoutKind.Sequential)]
internal struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
    public int Width => Right - Left;
    public int Height => Bottom - Top;
}
