using System.Collections.Generic;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using System;
using UnityEngine;

namespace Multiscreen.Util;

public class DisplayFocusManager : MonoBehaviour
{
    private int lastScreen;
    private Dictionary<int, IntPtr> displayToWindow = new Dictionary<int, IntPtr>();

    #region Windows API

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint message, UIntPtr wParam,
        StringBuilder text, uint flags, uint timeout, out UIntPtr result);


    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentProcessId();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    // GetWindowRect() structure
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out uint value, int valueSize);

    private const int DWMWA_CLOAKED = 14;
    private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

    // GetWindow() constants
    private const uint GW_HWNDPREV = 3;

    private const uint WM_GETTEXT = 0x000D;
    private const uint SMTO_BLOCK = 0x0001;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const uint WINDOW_TITLE_TIMEOUT_MS = 100;
    private const int MAX_WINDOW_TITLE_LENGTH = 256;
    #endregion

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

    private void OnApplicationFocus(bool hasFocus)
    {
        Logger.LogDebug($"DisplayFocusManager.OnApplicationFocus({hasFocus})");
    }

    private void Update()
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
        List<Tuple<IntPtr, string>> processWindows = new List<Tuple<IntPtr, string>>();
        uint currentPID = GetCurrentProcessId();

        EnumWindows((windowHandle, lParam) =>
        {
            GetWindowThreadProcessId(windowHandle, out uint windowPID);

            if (windowPID == currentPID)
            {
                var title = new StringBuilder(MAX_WINDOW_TITLE_LENGTH);
                IntPtr read = SendMessageTimeout(windowHandle, WM_GETTEXT, (UIntPtr)title.Capacity,
                    title, SMTO_BLOCK | SMTO_ABORTIFHUNG, WINDOW_TITLE_TIMEOUT_MS, out _);
                if (read != IntPtr.Zero)
                    processWindows.Add(Tuple.Create(windowHandle, title.ToString()));
            }

            return true;
        }, IntPtr.Zero);

        return processWindows;
    }

    private void GetFocus()
    {
        if (displayToWindow.TryGetValue(lastScreen, out IntPtr windowHandle))
        {
            //Make sure if the user has brought another window on top of this display, we don't steal focus

            if (IsWindowTopMostOnDisplay(windowHandle))
            {
                bool activated = SetForegroundWindow(windowHandle);
                Logger.LogDebug($"GetFocus() SetForegroundWindow returned {activated} for display {lastScreen}, handle: {windowHandle}");
            }
            else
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

        // Only windows above the target can cover it. The foreground window may be on another display.
        for (IntPtr currentWindow = GetWindow(windowHandle, GW_HWNDPREV);
             currentWindow != IntPtr.Zero;
             currentWindow = GetWindow(currentWindow, GW_HWNDPREV))
        {
            if (!IsWindowVisible(currentWindow) || IsIconic(currentWindow) ||
                MonitorFromWindow(currentWindow, MONITOR_DEFAULTTONEAREST) != monitor ||
                !GetWindowRect(currentWindow, out RECT currentRect) || !RectsOverlap(windowRect, currentRect) ||
                IsWindowCloaked(currentWindow))
                continue;

            Logger.LogDebug(() =>
            {
                var windowClass = new StringBuilder(MAX_WINDOW_TITLE_LENGTH);
                GetClassName(currentWindow, windowClass, MAX_WINDOW_TITLE_LENGTH);
                return $"IsWindowTopMostOnDisplay() Overlap above display {lastScreen}: {windowClass} " +
                       $"({currentRect.Left},{currentRect.Top}) to ({currentRect.Right},{currentRect.Bottom})";
            });
            return false;
        }

        Logger.LogDebug($"IsWindowTopMostOnDisplay() No overlapping windows above display {lastScreen}");
        return true;
    }

    private static bool IsWindowCloaked(IntPtr window)
    {
        return DwmGetWindowAttribute(window, DWMWA_CLOAKED, out uint cloaked, sizeof(uint)) == 0 &&
               cloaked != 0;
    }

    private static bool RectsOverlap(RECT first, RECT second)
    {
        return Math.Max(first.Left, second.Left) < Math.Min(first.Right, second.Right) &&
               Math.Max(first.Top, second.Top) < Math.Min(first.Bottom, second.Bottom);
    }
}
