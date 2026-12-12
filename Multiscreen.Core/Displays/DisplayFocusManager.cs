using System.Collections.Generic;
using System.Collections;
using System.Text;
using System;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;
using static Multiscreen.Displays.NativeMethods;

namespace Multiscreen.Displays;

public class DisplayFocusManager : MonoBehaviour
{
    private const string DISPLAY_FOCUS_MANAGER = "DisplayFocusManager";
    private static DisplayFocusManager _instance = null;

    internal static DisplayFocusManager Instance {
        get {
            if (_instance == null)
            {
                GameObject go = new(DISPLAY_FOCUS_MANAGER);
                _instance = go.AddComponent<DisplayFocusManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    internal static bool IsEnabled => _instance != null && _instance.enabled;

    private int lastScreen;
    private readonly Dictionary<int, IntPtr> displayToWindow = [];

    protected void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Logger.LogDebug($"DisplayFocusManager.Awake() Destroying duplicate instance");
            Destroy(this.gameObject);
            return;
        }
    }

    public IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(3f);

        Logger.LogDebug($"DisplayFocusManager.Start() runInBackground: {Application.runInBackground}");
        Application.runInBackground = true;

        Vector3 mousePos = Display.RelativeMouseAt(Input.mousePosition);
        lastScreen = mousePos.z >= 0 ? (int)mousePos.z : 0;


        Logger.LogDebug($"DisplayFocusManager.Start()  Enumerating Windows...");

        var windows = FindCurrentProcessWindows();
        foreach (var window in windows)
        {
            Logger.LogDebug($"Window hWnd: {window.Item1}, Title: \"{window.Item2}\"");

            if (window.Item2 == Application.productName || window.Item2 == "Railroader")
                displayToWindow[0] = window.Item1;
            else if (window.Item2 == "Unity Secondary Display")
                displayToWindow[1] = window.Item1;
        }
    }

    protected void OnApplicationFocus(bool hasFocus)
    {
        Logger.LogDebug($"DisplayFocusManager.OnApplicationFocus({hasFocus})");
    }

    public void Update()
    {
        Vector3 mousePos = Display.RelativeMouseAt(Input.mousePosition);
        int currentScreen = mousePos.z >= 0 ? (int)mousePos.z : 0;

        if (currentScreen != lastScreen)
        {
            Logger.LogDebug($"DisplayFocusManager.Update() Mouse Moved last: {lastScreen}, new: {currentScreen}, applicationIsFocused: {Application.isFocused}");

            lastScreen = currentScreen;

            if (Application.isFocused)
            {
                GetFocus();
            }
        }
    }

    private List<Tuple<IntPtr, string>> FindCurrentProcessWindows()
    {
        List<Tuple<IntPtr, string>> processWindows = [];
        uint currentPID = GetCurrentProcessId();

        IntPtr shellWindow = GetActiveWindow();
        IntPtr windowHandle = shellWindow;

        while (windowHandle != IntPtr.Zero)
        {
            GetWindowThreadProcessId(windowHandle, out uint windowPID);

            if (windowPID == currentPID)
            {
                StringBuilder title = new(MAX_WINDOW_TITLE_LENGTH);
                GetWindowText(windowHandle, title, MAX_WINDOW_TITLE_LENGTH);

                Tuple<IntPtr, string> newWin = new (windowHandle, title.ToString());

                processWindows.Add(newWin);
            }

            windowHandle = GetWindow(windowHandle, GW_HWNDNEXT);
        }

        return processWindows;
    }

    private void GetFocus()
    {
        if (displayToWindow.TryGetValue(lastScreen, out IntPtr windowHandle))
        {
            //Make sure if the user has brought another window on top of this display, we don't steal focus

            if (IsWindowTopMostOnDisplay(windowHandle))
            {
                Logger.LogDebug($"GetFocus() Setting focus to window handle: {windowHandle} for display {lastScreen}");
                SetForegroundWindow(windowHandle);
            }else
            {
                Logger.LogDebug($"GetFocus() Skipping focus");
            }
        }
    }

    private bool IsWindowTopMostOnDisplay(IntPtr windowHandle)
    {
        if (!GetWindowRect(windowHandle, out RECT windowRect) ||
            windowRect.Left >= windowRect.Right || windowRect.Top >= windowRect.Bottom)
        {
            Logger.LogDebug($"IsWindowTopMostOnDisplay() Could not read a valid target rectangle for display {lastScreen}");
            return false;
        }

        IntPtr monitor = MonitorFromWindow(windowHandle, MONITOR_DEFAULTTONEAREST);
        Logger.LogDebug($"IsWindowTopMostOnDisplay() MonitorFromWindow({windowHandle}): {monitor}, for display {lastScreen}");

        Logger.LogDebug($"IsWindowTopMostOnDisplay() Target window rect: {windowHandle}: {{({windowRect.Left},{windowRect.Top}),({windowRect.Right},{windowRect.Bottom})}}");

        // Only windows above the target can cover it. The foreground window may be on another display.
        for (IntPtr currentWindow = GetWindow(windowHandle, GW_HWNDPREV);
             currentWindow != IntPtr.Zero;
             currentWindow = GetWindow(currentWindow, GW_HWNDPREV))
        {
            Logger.LogDebug(() =>
            {
                StringBuilder title = new StringBuilder(MAX_WINDOW_TITLE_LENGTH);
                GetWindowText(currentWindow, title, MAX_WINDOW_TITLE_LENGTH);

                StringBuilder strClass = new StringBuilder(MAX_WINDOW_TITLE_LENGTH);
                GetClassName(currentWindow, strClass, MAX_WINDOW_TITLE_LENGTH);

                GetWindowThreadProcessId(currentWindow, out uint windowPID);

                return $"IsWindowTopMostOnDisplay() Checking window: {currentWindow}, Title: \"{title}\", Class: \"{strClass}\", Monitor: {MonitorFromWindow(currentWindow, MONITOR_DEFAULTTONEAREST)}, Target Monitor: {monitor}, windowPid: {windowPID}";
            });

            if (!IsWindowVisible(currentWindow) || IsIconic(currentWindow) ||
                MonitorFromWindow(currentWindow, MONITOR_DEFAULTTONEAREST) != monitor ||
                !GetWindowRect(currentWindow, out RECT currentRect))
                continue;

            Logger.LogDebug($"IsWindowTopMostOnDisplay() On same monitor - Window: {currentWindow}, Rect: {{({currentRect.Left},{currentRect.Top}),({currentRect.Right},{currentRect.Bottom})}}");
            if (RectsOverlap(windowRect, currentRect))
            {
                Logger.LogDebug($"IsWindowTopMostOnDisplay() Found overlapping window above target");
                return false;
            }
        }

        Logger.LogDebug($"IsWindowTopMostOnDisplay() Reached end of window list");
        return true;
    }

    private static bool RectsOverlap(RECT first, RECT second)
    {
        return Math.Max(first.Left, second.Left) < Math.Min(first.Right, second.Right) &&
               Math.Max(first.Top, second.Top) < Math.Min(first.Bottom, second.Bottom);
    }
}
