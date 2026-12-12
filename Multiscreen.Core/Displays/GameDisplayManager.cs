using Game;
using Multiscreen.Settings;
using Multiscreen.Util;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Multiscreen.Settings.DisplaySettings;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Displays;

internal static class GameDisplayManager
{
    private const string UNDOCK = "Canvas - Undock #";
    private const string MODALS = "Canvas - Modals";
    internal const float MIN_CANVAS_SCALE = 0.2f;
    internal const float MAX_CANVAS_SCALE = 2f;

    private static readonly List<GameDisplayInfo> gameDisplays = [];

    internal static int DisplayCount => gameDisplays.Count;
    internal static bool Initialised { get; private set; }

    internal static GameDisplayInfo GetByUnityDisplay(int unityDisplayIndex) =>
    gameDisplays.FirstOrDefault(d => d.UnityDisplayIndex == unityDisplayIndex);
    internal static GameDisplayInfo GetMain() =>
        gameDisplays.FirstOrDefault(d => d.IsMainDisplay);
    internal static int GetGameDisplayIndex(GameDisplayInfo display) =>
        gameDisplays.IndexOf(display);

    public static void InitialiseDisplays(ModSettings settings)
    {
        UnityDisplayMapper.Initialise();


        // Get Unity's display layout
        List<DisplayInfo> displays = [];
        Screen.GetDisplayLayout(displays);

        // No settings - register main game on current display
        settings.Displays ??= [];

        // Find the current display and monitor
        int currentDisplayIndex = displays.FindIndex(d => d.Equals(Screen.mainWindowDisplayInfo));
        var currentMonitor = UnityDisplayMapper.GetWindowsMonitorForUnityDisplay(currentDisplayIndex);
        if (currentDisplayIndex < 0 || currentMonitor == null)
        {
            Logger.Log("Could not identify the display the game is running on, skipping multiscreen setup");
            return;
        }

        Logger.Log($"Current Unity display: {currentDisplayIndex}, Monitor: {currentMonitor?.FriendlyName ?? "Unknown"}");

        UnityDisplayMapper.BuildSlots(currentMonitor);

        // Find all settings for main display that are currently connected
        var connectedMainDisplaySettings = settings.Displays
            .Where(d => d.Mode == DisplayModes.Main)
            .Where(d => MonitorManager.GetMonitors().Any(m => string.Equals(d.DeviceId, m.DeviceID, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        DisplaySettings mainDisplaySettings;

        if (connectedMainDisplaySettings.Count == 0)
        {
            // No settings for main display match a currently connected monitor
            // Create new display settings for the current display, continue with main display initialisation
            mainDisplaySettings = new DisplaySettings
            {
                Name = displays[currentDisplayIndex].name,
                DeviceId = currentMonitor.DeviceID,
                Mode = DisplayModes.Main,
                Scale = Preferences.GraphicsCanvasScale,
                AllowWindows = true
            };

            settings.Displays.Add(mainDisplaySettings);

        }
        else if (connectedMainDisplaySettings.Count == 1)
        {
            // Exactly one main display setting
            mainDisplaySettings = connectedMainDisplaySettings.First();

            // Check if current display matches the main display in settings
            bool isCurrentDisplayTheMainOne = string.Equals(
                currentMonitor.DeviceID,
                mainDisplaySettings.DeviceId,
                StringComparison.OrdinalIgnoreCase);

            if (!isCurrentDisplayTheMainOne)
            {
                // Current display is different from main in settings - move and restart
                Logger.Log($"Current display doesn't match main display in settings. Moving to {mainDisplaySettings.Name}");
                DisplayUtils.MoveAndRestartApplication(mainDisplaySettings, displays);
                return;
            }

            Logger.Log($"Current display matches main display in settings: {mainDisplaySettings.Name}");
        }
        else
        {
            // Multiple main display settings - check if current is one of them
            var settingForCurrentDisplay = connectedMainDisplaySettings.FirstOrDefault(
                d => string.Equals(d.DeviceId, currentMonitor?.DeviceID, StringComparison.OrdinalIgnoreCase));

            if (settingForCurrentDisplay != null)
            {
                // Current display is one of the main displays in settings
                mainDisplaySettings = settingForCurrentDisplay;
                Logger.Log($"Multiple main displays in settings. Current display is one of them - using it: {mainDisplaySettings.Name}");

                // Set other main displays to Secondary
                foreach (var otherMain in connectedMainDisplaySettings.Where(d => d != mainDisplaySettings))
                {
                    otherMain.Mode = DisplayModes.ExtraWindows;
                    Logger.Log($"Changed '{otherMain.Name}' from Main to Secondary mode");
                }
            }
            else
            {
                // Current display is not in the main displays
                mainDisplaySettings = connectedMainDisplaySettings[0];
                Logger.Log($"Current display is not among main displays in settings. Moving to: {mainDisplaySettings.Name}");
                DisplayUtils.MoveAndRestartApplication(mainDisplaySettings, displays);
                return; // Early return since we're restarting
            }
        }

        Logger.LogDebug($"InitialiseMain({mainDisplaySettings.Name}, {currentDisplayIndex})");
        InitialiseMain(mainDisplaySettings, currentDisplayIndex);

        // Find all settings for other displays that are currently connected
        var connectedOtherDisplaySettings = settings.Displays
                .Where(d => d.Mode != DisplayModes.Disabled && d.Mode != DisplayModes.Main)
                .Where(d => MonitorManager.GetMonitors().Any(m => string.Equals(d.DeviceId, m.DeviceID, StringComparison.OrdinalIgnoreCase)))
                .ToList();

        // Activate additional displays from settings
        foreach (var displaySetting in connectedOtherDisplaySettings)
        {
            var monitor = MonitorManager.GetMonitors().First
            (
                m => string.Equals(m.DeviceID, displaySetting.DeviceId, StringComparison.OrdinalIgnoreCase)
            );

            int unityIndex = UnityDisplayMapper.GetUnityIndexForMonitor(monitor);

            // display 0 is reserved and must be either the main display or not used
            if (unityIndex < 0 || unityIndex == currentDisplayIndex)
                Logger.Log($"Skipping '{displaySetting.Name}': no Unity display, or it is the main display");
            else
                ActivateDisplay(unityIndex, displaySetting);
        }

        //DrawDisplayLayout();
    }

    private static void InitialiseMain(DisplaySettings settings, int logicDisplay = 0)
    {

        var dispInfo = new GameDisplayInfo
        {
            UnityDisplayIndex = logicDisplay,
            DeviceId = settings.DeviceId,
            IsMainDisplay = true,
            Settings = settings,
        };

        gameDisplays.Add(dispInfo);

        Logger.LogDebug($"InitialiseMain() Main Display: {logicDisplay}");

        if (logicDisplay != 0)
        {
            List<DisplayInfo> displays = [];
            Screen.GetDisplayLayout(displays);

            //Screen.MoveMainWindowTo(displays[logicDisplay], new Vector2Int(0, 0));
        }

        Multiscreen.CoroutineRunner.StartCoroutine(WaitForModals(dispInfo));
    }

    private static IEnumerator WaitForModals(GameDisplayInfo info)
    {
        GameObject modalContainer = null;

        // Find MODALS container
        yield return new WaitUntil(() => modalContainer = GameObject.Find(MODALS));

        Logger.Log("WaitForModals() Found Modals container");

        info.DockContainer = modalContainer;

        Initialised = true;
        WindowUtils.ProcessQueuedWindows();
    }

    public static void ActivateDisplay(int displayIndex, DisplaySettings settings)
    {
        Logger.Log($"Display {displayIndex} Activating...");

        // Create active display info
        var newDisplay = new GameDisplayInfo
        {
            UnityDisplayIndex = displayIndex,
            DeviceId = settings.DeviceId,
            Settings = settings,
        };

        var targetDisplay = Display.displays[displayIndex];
        Logger.LogDebug($"Display {displayIndex}: {targetDisplay.systemWidth}x{targetDisplay.systemHeight}");

        Screen.fullScreen = true;
        targetDisplay.Activate();
        targetDisplay.SetRenderingResolution(targetDisplay.systemWidth, targetDisplay.systemHeight);
        targetDisplay.SetParams(targetDisplay.systemWidth, targetDisplay.systemHeight, 0, 0);

        //Create a new camera for the display
        var camera = CreateDisplayCamera(displayIndex);

        // Create and setup canvas
        CreateDisplayCanvas(displayIndex, camera).Deconstruct(out var canvas, out var scaler);
        newDisplay.DockContainer = canvas;
        newDisplay.CanvasScaler = scaler;

        WindowUtils.UpdateScale(newDisplay, settings.Scale);

        var bg = SetupBackground(canvas, settings);
        newDisplay.Background = bg;

        // Store in active display
        gameDisplays.Add(newDisplay);

        Logger.Log($"Display {displayIndex} Activated");
    }

    internal static void SyncMainDisplayScale()
    {
        var main = gameDisplays.FirstOrDefault(d => d.IsMainDisplay);
        if (main?.Settings != null)
            main.Settings.Scale = Preferences.GraphicsCanvasScale;
    }

    internal static GameDisplayInfo GetByDeviceId(string deviceId)
    {
        if (string.IsNullOrEmpty(deviceId))
            return null;

        return gameDisplays.FirstOrDefault(d =>
            string.Equals(d.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));
    }

    internal static DisplaySettings GetDisplaySettings(string deviceId, bool forSettings = false)
    {
        var display = GetByDeviceId(deviceId);

        if (display?.Settings == null)
            return null;

        if (display.DockContainer == null && !forSettings)
            return null;

        return display.Settings;
    }

    public static GameObject GetDisplayContainerFromIndex(int displayIndex)
    {
        //todo: update to access list of active displays
        if (displayIndex < 0 || displayIndex > gameDisplays.Count - 1)
            return null;

        return gameDisplays[displayIndex].DockContainer;
    }

    public static int GetDisplayIndexForContainer(GameObject container)
    {
        if (container == null)
            return 0;

        // Check active displays first for exact match
        for (int i = 0; i < gameDisplays.Count; i++)
        {
            if (gameDisplays[i].DockContainer == container)
                return i;
        }

        // Fallback to name-based lookup
        string containerName = container.name;

        if (containerName == MODALS)
            return 0;

        if (containerName.StartsWith(UNDOCK) && int.TryParse(containerName.Substring(UNDOCK.Length), out int unityIndex))
        {
            int index = gameDisplays.FindIndex(d => d.UnityDisplayIndex == unityIndex);
            return index >= 0 ? index : 0;
        }

        // Default to main display if no match found
        return 0;
    }

    internal static Camera CreateDisplayCamera(int displayIndex)
    {
        var cameraGO = new GameObject($"Display{displayIndex}Camera");
        var camera = cameraGO.AddComponent<Camera>();
        camera.targetDisplay = displayIndex;
        camera.cullingMask = 0; // Fix for trees rendering
        cameraGO.SetActive(true);
        return camera;
    }

    internal static Tuple<GameObject, CanvasScaler> CreateDisplayCanvas(int displayIndex, Camera camera)
    {
        var canvasGO = new GameObject(UNDOCK + displayIndex)
        {
            layer = 5 // GUI layer
        };

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;
        canvas.worldCamera = camera;
        canvas.targetDisplay = displayIndex;

        var cs = canvasGO.AddComponent<CanvasScaler>();
                
        canvasGO.AddComponent<GraphicRaycaster>();
        canvasGO.SetActive(true);

        return new(canvas.gameObject, cs);
    }

    internal static RawImage SetupBackground(GameObject canvas, DisplaySettings settings)
    {
        var background = canvas.AddComponent<RawImage>();

        background.enabled = settings.SolidBg;

        if (ColorUtility.TryParseHtmlString(settings.BgColour, out Color newCol))
            background.color = newCol;
        else
            background.color = Color.black;

        return background;
    }
}
