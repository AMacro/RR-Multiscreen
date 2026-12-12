using Multiscreen.Util;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using static Multiscreen.Displays.NativeMethods;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Displays;

internal static class DisplayDiagnostics
{
    public static void LogSystemDisplayConfiguration()
    {
        StringBuilder sb = new();
        sb.AppendLine("\r\n===== SYSTEM DISPLAY CONFIGURATION =====");

        // 1. Log all adapters first using the existing cache method
        sb.AppendLine("\r\n--- Graphics Adapters ---");
        var adapters = MonitorManager.GetDisplayDevices();

        if (adapters.Count == 0)
        {
            sb.AppendLine("No display adapters found");
        }
        else
        {
            int adapterIndex = 0;
            foreach (var adapterEntry in adapters)
            {
                var adapter = adapterEntry.Value;
                sb.AppendLine($"{(adapterIndex > 0 ? "\r\n" : "")}Adapter {adapterIndex}: {adapter.DeviceName}");
                sb.AppendLine($"\tDescription: {adapter.DeviceString}");
                sb.AppendLine($"\tDeviceID: {adapter.DeviceID}");
                sb.AppendLine($"\tState: {adapter.StateFlags}");

                // For each adapter, log its monitors
                int monitorCount = 0;
                DISPLAY_DEVICE monitor = new() { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };

                for (uint monitorIndex = 0; EnumDisplayDevices(adapter.DeviceName, monitorIndex, ref monitor, 0); monitorIndex++)
                {
                    monitorCount++;
                    sb.AppendLine($"\tMonitor {monitorIndex}: {monitor.DeviceString}");
                    sb.AppendLine($"\t\tDeviceID: {monitor.DeviceID}");
                    // Reset for next monitor
                    monitor = new() { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };
                }

                if (monitorCount == 0)
                {
                    sb.AppendLine("\tNo monitors found for this adapter");
                }

                adapterIndex++;
            }
        }

        // 2. Log the actual monitor layout
        sb.AppendLine("\r\n--- Active Monitor Layout ---");
        var monitors = MonitorManager.GetMonitors();

        if (monitors.Count == 0)
        {
            sb.AppendLine("No active monitors found");
        }
        else
        {
            for (int i = 0; i < monitors.Count; i++)
            {
                var monitor = monitors[i];
                int width = monitor.Bounds.Right - monitor.Bounds.Left;
                int height = monitor.Bounds.Bottom - monitor.Bounds.Top;

                sb.AppendLine($"{(i > 0 ? "\r\n" : "")}Monitor: {monitor.Name}");
                sb.AppendLine($"\tDevice: {monitor.FriendlyName}");
                sb.AppendLine($"\tDeviceID: {monitor.DeviceID}");
                sb.AppendLine($"\tHandle: {monitor.Handle}");
                sb.AppendLine($"\tPosition: ({monitor.Bounds.Left}, {monitor.Bounds.Top})");
                sb.AppendLine($"\tResolution: {width} x {height}");
                sb.AppendLine($"\tPrimary: {(monitor.IsPrimary ? "Yes" : "No")}");
            }
        }

        sb.AppendLine("========================================");
        Logger.Log(sb.ToString());
    }

    public static void LogUnityDisplayInfo()
    {
        List<DisplayInfo> displays = [];
        Screen.GetDisplayLayout(displays);

        StringBuilder sb = new();
        sb.AppendLine("\r\n===== UNITY DISPLAY INFORMATION =====");

        if (displays.Count == 0)
        {
            sb.AppendLine("No displays found!");
        }
        else
        {
            for (int i = 0; i < displays.Count; i++)
            {
                var display = displays[i];

                sb.AppendLine($"\r\nDisplay {i}: {display.name}");
                sb.AppendLine($"\tHandle: {display.GetHandle()}");
                sb.AppendLine($"\tResolution: {display.width} x {display.height}");
                sb.AppendLine($"\tRefresh Rate: {display.refreshRate.value} Hz"); // Convert from thousandths to Hz
                sb.AppendLine($"\tWork Area:");
                sb.AppendLine($"\t\tPosition: ({display.workArea.x}, {display.workArea.y})");
                sb.AppendLine($"\t\tSize: {display.workArea.width} x {display.workArea.height}");

                // Additional information from Unity's Screen class
                if (i < Display.displays.Length)
                {
                    var unityDisplay = Display.displays[i];
                    sb.AppendLine($"\tSystem Resolution: {unityDisplay.systemWidth} x {unityDisplay.systemHeight}");
                    sb.AppendLine($"\tRenderingWidth/Height: {unityDisplay.renderingWidth} x {unityDisplay.renderingHeight}");
                    sb.AppendLine($"\tActive: {unityDisplay.active}");
                }

                // Display index information
                if (i == 0)
                {
                    sb.AppendLine($"\tMain Display: Yes");
                }
                else
                {
                    sb.AppendLine($"\tMain Display: No");
                }
            }
        }

        sb.AppendLine("\r\n--- Additional Screen Information ---");
        sb.AppendLine($"Current Resolution: {Screen.currentResolution.width} x {Screen.currentResolution.height} @ {Screen.currentResolution.refreshRateRatio} Hz");
        sb.AppendLine($"Full Screen: {Screen.fullScreen}");
        sb.AppendLine($"Full Screen Mode: {Screen.fullScreenMode}");
        sb.AppendLine($"System Resolution: {Screen.width} x {Screen.height}");

        sb.AppendLine("========================================");

        Logger.Log(sb.ToString());
    }

    public static void LogUnityDisplayInfo2()
    {
        List<Display> displays = Display.displays.ToList();

        StringBuilder sb = new();
        sb.AppendLine("\r\n===== UNITY DISPLAY INFORMATION 2 =====");

        if (displays.Count == 0)
        {
            sb.AppendLine("No displays found!");
        }
        else
        {
            for (int i = 0; i < displays.Count; i++)
            {
                var display = displays[i];

                sb.AppendLine($"\r\nDisplay: {i}");
                sb.AppendLine($"\tHandle: {display.GetNativeDisplay()}");
                sb.AppendLine($"\tResolution: {display.renderingWidth} x {display.renderingHeight}");
                sb.AppendLine($"\t\tSize: {display.systemWidth} x {display.systemHeight}");

                // Additional information from Unity's Screen class
                if (i < Display.displays.Length)
                {
                    var unityDisplay = Display.displays[i];
                    sb.AppendLine($"\tSystem Resolution: {unityDisplay.systemWidth} x {unityDisplay.systemHeight}");
                    sb.AppendLine($"\tRenderingWidth/Height: {unityDisplay.renderingWidth} x {unityDisplay.renderingHeight}");
                    sb.AppendLine($"\tActive: {unityDisplay.active}");
                }

                // Display index information
                if (i == 0)
                {
                    sb.AppendLine($"\tMain Display: Yes");
                }
                else
                {
                    sb.AppendLine($"\tMain Display: No");
                }
            }
        }

        sb.AppendLine("\r\n--- Additional Screen Information ---");
        sb.AppendLine($"Current Resolution: {Screen.currentResolution.width} x {Screen.currentResolution.height} @ {Screen.currentResolution.refreshRateRatio} Hz");
        sb.AppendLine($"Full Screen: {Screen.fullScreen}");
        sb.AppendLine($"Full Screen Mode: {Screen.fullScreenMode}");
        sb.AppendLine($"System Resolution: {Screen.width} x {Screen.height}");

        sb.AppendLine("========================================");

        Logger.Log(sb.ToString());
    }

#if DEBUG
    public static void DrawDisplayLayout()
    {
        // Ensure monitors are enumerated
        var monitors = MonitorManager.GetMonitors();

        // Validate we have monitors to draw
        if (monitors == null || monitors.Count == 0)
        {
            Logger.Log("No monitors detected to draw layout");
            return;
        }

        int width = 1920;
        int height = 1080;

        // Calculate monitor bounds
        int minX = monitors.Min(m => m.Bounds.Left);
        int minY = monitors.Min(m => m.Bounds.Top);
        int maxX = monitors.Max(m => m.Bounds.Right);
        int maxY = monitors.Max(m => m.Bounds.Bottom);

        Logger.Log($"Monitor bounds: ({minX},{minY}) to ({maxX},{maxY})");

        // Calculate spacing for both directions
        float spacingX = (maxX - minX) * 0.02f;
        float spacingY = (maxY - minY) * 0.02f;

        // Count unique vertical and horizontal positions
        int uniqueVerticalPositions = monitors.Select(m => m.Bounds.Top).Distinct().Count();
        int uniqueHorizontalPositions = monitors.Select(m => m.Bounds.Left).Distinct().Count();

        // Calculate total dimensions including spacing
        float totalWidth = maxX - minX + (spacingX * (uniqueHorizontalPositions - 1));
        float totalHeight = maxY - minY + (spacingY * (uniqueVerticalPositions - 1));

        // Calculate scale to fit everything with padding
        float scaleX = width * 0.8f / totalWidth;
        float scaleY = height * 0.8f / totalHeight;
        float scale = Mathf.Min(scaleX, scaleY);

        Logger.Log($"Scale factor: {scale}");

        // Calculate centering offsets
        float scaledTotalWidth = totalWidth * scale;
        float scaledTotalHeight = totalHeight * scale;
        float centerOffsetX = (width - scaledTotalWidth) * 0.5f;
        float centerOffsetY = (height - scaledTotalHeight) * 0.5f;

        // Create rendering resources
        RenderTexture dest = RenderTexture.GetTemporary(width, height, 24);
        Material blitMaterial = new(Shader.Find("Unlit/Texture"))
        {
            color = Color.white
        };

        // Setup rendering
        Graphics.SetRenderTarget(dest);
        GL.Clear(true, true, Color.black);
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, width, height, 0);

        // Draw each monitor
        foreach (var monitor in monitors)
        {
            // Calculate spacing offsets in both directions
            int monitorsToLeft = monitors.Count(m => m.Bounds.Left < monitor.Bounds.Left);
            int monitorsAbove = monitors.Count(m => m.Bounds.Top < monitor.Bounds.Top);

            float x = (monitor.Bounds.Left - minX) * scale + (monitorsToLeft * spacingX * scale) + centerOffsetX;
            float y = (monitor.Bounds.Top - minY) * scale + (monitorsAbove * spacingY * scale) + centerOffsetY;
            float w = (monitor.Bounds.Right - monitor.Bounds.Left) * scale;
            float h = (monitor.Bounds.Bottom - monitor.Bounds.Top) * scale;

            Logger.Log($"Drawing monitor at ({x},{y}) size: {w}x{h}");
            Graphics.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, blitMaterial);
        }

        GL.PopMatrix();

        // Save result
        Texture2D finalTex = new(width, height, TextureFormat.RGB24, false);
        RenderTexture.active = dest;
        finalTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        finalTex.Apply();

        File.WriteAllBytes(Path.Combine(Multiscreen.ModContext.ModDirectory, "DisplayLayout.png"), finalTex.EncodeToPNG());

        // Cleanup
        RenderTexture.ReleaseTemporary(dest);
    }
#endif
}
