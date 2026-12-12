using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Multiscreen.Util;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Displays;

internal static class UnityDisplayMapper
{
    private static readonly Dictionary<int, MonitorInfo> unityToWindowsMonitorMap = [];
    private static readonly Dictionary<ulong, int> handleToSlot = [];

    internal static int GetTargetDisplayForMonitor(MonitorInfo m) =>
    m != null && handleToSlot.TryGetValue(m.Handle, out var s) ? s : -1;

    /// <summary>
    /// Subscribes to Unity display changes and builds the initial monitor cache and mapping.
    /// </summary>
    internal static void Initialise()
    {
        // Avoid double subscription if called more than once
        Display.onDisplaysUpdated -= OnDisplaysUpdated;
        Display.onDisplaysUpdated += OnDisplaysUpdated;

        OnDisplaysUpdated();
    }

    /// <summary>
    /// Maps Unity display indices to Windows monitor information using handles
    /// </summary>
    private static void MapUnityDisplaysToWindowsDisplays()
    {
        unityToWindowsMonitorMap.Clear();

        var windowsMonitors = MonitorManager.GetMonitors().ToArray();

        // Get Unity displays
        List<DisplayInfo> unityDisplays = [];
        Screen.GetDisplayLayout(unityDisplays);

        Logger.LogDebug($"Mapping {unityDisplays.Count} Unity displays to {windowsMonitors.Count()} Windows monitors");

        for (int unityIndex = 0; unityIndex < unityDisplays.Count; unityIndex++)
        {
            var unityDisplay = unityDisplays[unityIndex];

            int monitorIndex = 0;
            bool found = false;
            while (monitorIndex < windowsMonitors.Length)
            {
                if (unityDisplay.GetHandle() == windowsMonitors[monitorIndex].Handle)
                {
                    found = true;
                    break;
                }
                monitorIndex++;
            }

            if (found)
            {
                var monitor = windowsMonitors[monitorIndex];
                unityToWindowsMonitorMap[unityIndex] = monitor;

                Logger.LogDebug($"Mapped Unity display {unityIndex} ({unityDisplay.name}) to Windows monitor: {monitor.Name}, {monitor.FriendlyName}");
            }
            else
            {
                Logger.Log($"Warning: Could not find Windows monitor with handle {unityDisplay.GetHandle()} for Unity display {unityDisplay.name} - {unityDisplay.width}x{unityDisplay.height} {unityIndex}");
            }
        }
    }

    /// <summary>
    /// Gets Windows monitor information for a Unity display index
    /// </summary>
    /// <param name="unityDisplayIndex">The Unity display index to look up</param>
    /// <returns>Corresponding Windows monitor info, or null if not found</returns>
    internal static MonitorInfo GetWindowsMonitorForUnityDisplay(int unityDisplayIndex)
    {
        // Make sure mapping exists
        //if (unityToWindowsMonitorMap.Count == 0)
        //    MapUnityDisplaysToWindowsDisplays();

        if (unityToWindowsMonitorMap.TryGetValue(unityDisplayIndex, out MonitorInfo monitor))
        {
            return monitor;
        }

        return null;
    }

    internal static int GetUnityIndexForMonitor(MonitorInfo monitor)
    {
        foreach (var kvp in unityToWindowsMonitorMap)
        {
            if (kvp.Value.Handle == monitor.Handle)
                return kvp.Key;
        }

        return -1;
    }

    /// <summary>
    /// Builds the Display.displays slot for each monitor. Call after the main monitor is known.
    /// </summary>
    internal static void BuildSlots(MonitorInfo mainMonitor)
    {
        handleToSlot.Clear();

        // Rule B: the main window owns slot 0. Change the first line if the log shows rule A.
        handleToSlot[mainMonitor.Handle] = 0;

        var rest = unityToWindowsMonitorMap.Values
            .Where(m => m.Handle != mainMonitor.Handle)
            .OrderBy(m => m.Bounds.Left)
            .ThenBy(m => m.Bounds.Top)
            .ToList();

        for (int i = 0; i < rest.Count; i++)
            handleToSlot[rest[i].Handle] = i + 1;

        // Verify against what Unity reports
        foreach (var m in unityToWindowsMonitorMap.Values)
        {
            int slot = handleToSlot[m.Handle];
            if (slot >= Display.displays.Length) continue;
            var d = Display.displays[slot];
            bool ok = d.systemWidth == m.Bounds.Width && d.systemHeight == m.Bounds.Height;
            Logger.Log($"Slot {slot} -> {m.FriendlyName} {m.Bounds.Width}x{m.Bounds.Height}; Unity reports {d.systemWidth}x{d.systemHeight} {(ok ? "OK" : "MISMATCH")}");
        }
    }

    private static void OnDisplaysUpdated()
    {
        Logger.Log("DisplaysUpdated");
        MonitorManager.GetMonitors(true);
        MapUnityDisplaysToWindowsDisplays();
    }
}
