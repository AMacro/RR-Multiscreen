using Multiscreen.Displays;
using Multiscreen.Settings;
using System.Collections.Generic;
using System.Collections;
using System;
using UnityEngine;

namespace Multiscreen.Util;

public static class DisplayUtils
{
    private const int APP_ID = 1683150;
    public static void MoveAndRestartApplication(DisplaySettings targetSettings, List<DisplayInfo> displays)
    {
        // Find the Unity display that matches the target device ID
        int targetDisplayIndex = -1;
        for (int i = 0; i < displays.Count; i++)
        {
            var monitor = UnityDisplayMapper.GetWindowsMonitorForUnityDisplay(i);
            if (monitor != null && string.Equals(monitor.DeviceID, targetSettings.DeviceId, StringComparison.OrdinalIgnoreCase))
            {
                targetDisplayIndex = i;
                break;
            }
        }

        if (targetDisplayIndex >= 0)
        {
            // Start the move coroutine
            Multiscreen.CoroutineRunner.StartCoroutine(MoveDisplayAndRestart(displays[targetDisplayIndex]));
        }
        else
        {
            Logger.Log($"Warning: Could not find Unity display for target display {targetSettings.Name}");
        }
    }

    private static IEnumerator MoveDisplayAndRestart(DisplayInfo targetDisplay)
    {
        Logger.Log($"Moving game window to display: {targetDisplay.name} ({targetDisplay.width}x{targetDisplay.height})");

        //Switch to windowed mode (can't move windows in fullscreen)
        FullScreenMode originalMode = Screen.fullScreenMode;

        Logger.Log("Switching to windowed mode");
        Screen.fullScreenMode = FullScreenMode.Windowed;

        // Wait 1 frame to ensure mode change is applied
        yield return null;

        // Change resolution to match the target display
        Logger.Log($"Setting resolution to {targetDisplay.width}x{targetDisplay.height}");
        Screen.SetResolution(targetDisplay.width, targetDisplay.height, false);

        // Wait 1 frame to ensure mode change is applied
        yield return null;

        // Move the window
        Logger.Log("Moving window");
        AsyncOperation moveOperation = Screen.MoveMainWindowTo(in targetDisplay, new Vector2Int(0, 0));

        // Wait for the move to complete
        while (!moveOperation.isDone)
        {
            yield return null;
        }

        Logger.Log($"Returning to fullscreen mode: {originalMode}");
        Screen.fullScreenMode = originalMode;

        // Wait 1 frame to ensure mode change is applied
        yield return null;

        Logger.Log("Display move complete, preparing to restart");
        yield return new WaitForSeconds(1.0f);

        RestartApplication();
    }

    public static void RestartApplication()
    {
        Logger.Log("Requesting restart via Steam");

        // Launch the game via Steam protocol URI
        string steamProtocolUri = $"steam://rungameid/{APP_ID}";

        System.Diagnostics.Process.Start(steamProtocolUri);
        Logger.Log("Exiting application for restart");
        Application.Quit();
    }
}
