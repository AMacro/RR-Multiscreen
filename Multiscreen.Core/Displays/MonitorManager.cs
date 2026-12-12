using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using static Multiscreen.Displays.NativeMethods;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Displays;

internal static class MonitorManager
{
    private static readonly List<MonitorInfo> cachedMonitorInfo = [];

    /// <summary>
    /// Retrieves information about all active monitors in the system.
    /// </summary>
    /// <remarks>
    /// This method enumerates all monitors currently attached to the desktop and collects
    /// information about each one, including position, size, device identifiers, and
    /// friendly names. 
    /// 
    /// For each monitor, it attempts to get the physical monitor device ID, which can be
    /// used to uniquely identify monitors across system restarts and display configuration
    /// changes. If a proper device ID cannot be obtained, a fallback ID is generated based
    /// on monitor properties.
    /// </remarks>
    /// <returns>
    /// A list of <see cref="MonitorInfo"/> objects
    /// </returns>
    public static IReadOnlyList<MonitorInfo> GetMonitors(bool refresh = false)
    {
        if (refresh)
            cachedMonitorInfo.Clear();

        if (cachedMonitorInfo.Count > 0)
            return cachedMonitorInfo;

        // Pre-cache all display adapters (essentially, gfx cards)
        var adapterCache = GetDisplayDevices();
        // Pre-cache all display monitors (this may be an issue with casting to tablets)
        var displayMonitors = GetDisplayMonitors();

        foreach (var monitor in displayMonitors)
        {
            // Look up the adapter in our cache
            if (adapterCache.TryGetValue(monitor.Name, out DISPLAY_DEVICE displayAdapter))
            {
                // We found the adapter, now let's get the monitor attached to it
                if (GetMonitorDeviceInfo(displayAdapter.DeviceName, out DISPLAY_DEVICE monitorDevice))
                {
                    monitor.DeviceID = monitorDevice.DeviceID;
                    monitor.FriendlyName = monitorDevice.DeviceString;

                    Logger.LogDebug($"Monitor: {monitor.Name}, Monitor Device ID: {monitorDevice.DeviceID}, Monitor Name: {monitorDevice.DeviceString}, Monitor Handle: {monitor.Handle}");
                }
                else
                {
                    //No monitor info returned
                    monitor.DeviceID = CreateFallbackDeviceID(monitor);
                    monitor.FriendlyName = $"Unknown Monitor ({monitor.Name})";

                    Logger.Log($"Warning: No monitor info available for monitor {monitor.Name}, using fallback ID: {monitor.DeviceID}");
                }
            }
            else
            {
                // We found a monitor but no matching adapter
                monitor.DeviceID = CreateFallbackDeviceID(monitor);

                Logger.Log($"Warning: No adapter found for monitor {monitor.Name}, using fallback ID: {monitor.DeviceID}");
            }
        }

        NormaliseLayout(displayMonitors);

        cachedMonitorInfo.AddRange(displayMonitors);

        return cachedMonitorInfo;
    }

    /// <summary>
    /// Enumerate all system display devices (graphics cards)
    /// </summary>
    /// <returns>A dictionary mapping device names to DISPLAY_DEVICE structures</returns>
    internal static Dictionary<string, DISPLAY_DEVICE> GetDisplayDevices()
    {
        var adapterCache = new Dictionary<string, DISPLAY_DEVICE>(StringComparer.OrdinalIgnoreCase);

        DISPLAY_DEVICE adapter = new() { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };

        for (uint i = 0; EnumDisplayDevices(null, i, ref adapter, 0); i++)
        {
            // Store in cache using DeviceName as key
            adapterCache[adapter.DeviceName] = adapter;

            // Reset for next adapter
            adapter = new() { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };
        }

        return adapterCache;
    }

    /// <summary>
    /// Enumerate all system display monitors
    /// </summary>
    /// <returns>A list of <see cref="MonitorInfo"/> objects</returns>
    private static List<MonitorInfo> GetDisplayMonitors()
    {
        List<MonitorInfo> displayCache = [];

        // Enumerate all monitors
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
            // delegate called for each monitor
            (IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData) =>
            {
                MONITORINFOEX mi = new() { Size = Marshal.SizeOf(typeof(MONITORINFOEX)) };
                if (GetMonitorInfo(hMonitor, ref mi))
                {
                    var monitorInfo = new MonitorInfo
                    {
                        Name = mi.DeviceName,
                        Handle = (ulong)hMonitor,
                        IsPrimary = mi.Flags == 1,
                        Bounds = mi.Monitor,
                    };

                    displayCache.Add(monitorInfo);
                }

                return true;
            }, IntPtr.Zero);

        return displayCache;
    }

    /// <summary>
    /// Retrieves information about the monitor associated with the specified display adapter.
    /// </summary>
    /// <param name="adapterName">The name of the display adapter to query for monitor information.</param>
    /// <param name="monitorDevice">When this method returns, contains the monitor device information.</param>
    /// <returns>true if the monitor information was successfully retrieved; otherwise, false.</returns>
    private static bool GetMonitorDeviceInfo(string adapterName, out DISPLAY_DEVICE monitorDevice)
    {
        monitorDevice = new DISPLAY_DEVICE();
        monitorDevice.cb = Marshal.SizeOf(monitorDevice);

        // Get the monitor attached to this adapter (iDevNum = 0 for the first/primary monitor)
        return EnumDisplayDevices(adapterName, 0, ref monitorDevice, 0);
    }

    /// <summary>
    /// Calculate nomalised monitor bounds
    /// </summary>
    /// <param name="monitors">The list of monitors to normalise.</param>
    private static void NormaliseLayout(List<MonitorInfo> monitors)
    {
        // Find the leftmost and topmost coordinates
        int minX = monitors.Min(m => m.Bounds.Left);
        int minY = monitors.Min(m => m.Bounds.Top);

        // Shift all monitors so the leftmost and topmost points are at (0,0)
        foreach (var monitor in monitors)
        {
            monitor.NormalisedBounds = new RECT
            {
                Left = monitor.Bounds.Left - minX,
                Right = monitor.Bounds.Right - minX,
                Top = monitor.Bounds.Top - minY,
                Bottom = monitor.Bounds.Bottom - minY
            };
        }
    }

    /// <summary>
    /// Creates a fallback device ID for a monitor when the actual device ID cannot be retrieved.
    /// </summary>
    /// <param name="monitor">The monitor for which to create a fallback device ID.</param>
    /// <returns>The fallback device ID string.</returns>
    private static string CreateFallbackDeviceID(MonitorInfo monitor)
    {
        int width = monitor.Bounds.Right - monitor.Bounds.Left;
        int height = monitor.Bounds.Bottom - monitor.Bounds.Top;
        return $"FALLBACK_{monitor.Name}_{width}x{height}_{monitor.IsPrimary}";
    }
}
