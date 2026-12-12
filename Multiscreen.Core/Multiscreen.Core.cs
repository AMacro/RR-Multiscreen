using HarmonyLib;
using Multiscreen.Displays;
using Multiscreen.Patches.Misc;
using Multiscreen.Settings;
using Railroader.Modding;
using System;
using System.Collections.Generic;
using UI.Common;
using UnityEngine;
using UnityEngine.SceneManagement;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen;

public sealed class Multiscreen : IModEntryPoint
{
    public static IModContext ModContext;

    public static ModSettings settings;
    public static Harmony harmony = null;

    public static bool userPrefFullScr;

    public static CoroutineRunner CoroutineRunner;

    private static bool hasLoaded = false;

    public void OnModLoad(IModContext context)
    {
        if (hasLoaded)
        {
            Logger.Log("Already loaded, skipping...");
            return;
        }
        context.Log.Info($"Loaded from {context.ModDirectory}");

        ModContext = context;

        settings = ModSettings.Load(ModContext.ModDirectory);

        try
        {
            Logger.Log($"Game Version: {Application.version}");


            DisplayDiagnostics.LogSystemDisplayConfiguration();
            DisplayDiagnostics.LogUnityDisplayInfo();
            DisplayDiagnostics.LogUnityDisplayInfo2();

            var coroutineObj = new GameObject("Multiscreen CoroutineRunner");
            GameObject.DontDestroyOnLoad(coroutineObj);
            coroutineObj.SetActive(true);
            CoroutineRunner = coroutineObj.AddComponent<CoroutineRunner>();

            //get user preference
            userPrefFullScr = Screen.fullScreen;
            Logger.Log($"User Preference 'Full screen': {userPrefFullScr}");

            SceneManager.sceneLoaded += SceneLoaded;

            //Apply patches
            Logger.Log("Patching...");
            harmony = new Harmony(ModContext.ModIdentifier);
            harmony.PatchAll();
            Logger.Log("Patched");

            LogDisplayInfo();

            AppDomain.CurrentDomain.AssemblyLoad += (sender, args) =>
            {
                Logger.LogDebug($"Assembly loaded: {args.LoadedAssembly.FullName}");
                WindowManagerGetWindow_Patch.PatchIfRequiered(args.LoadedAssembly);
            };

            GameDisplayManager.InitialiseDisplays(settings);
            DisplayFocusManager.Instance.enabled = settings.FocusManager;
            
            GameObject updateChecker = new("UpdateChecker");
            GameObject.DontDestroyOnLoad(updateChecker);
            updateChecker.AddComponent<UpdateCheck>();

            hasLoaded = true;

            if (Display.displays.Length <= 1)
            {
                Logger.Log("Less than 2 displays detected, nothing to do...");
                return;
            }

            string message = "";
            bool showMessage = false;

            if(settings.LastRun == -1)
            {
                message = "Multiscreen mod has loaded successfully!\r\n\r\nPlease click the 'Multiscreen Mod' button on the main menu to configure your screens.";
                showMessage = true;
            }

            if (showMessage)
                ModalAlertController.PresentOkay("Multiscreen", message, null);

            if (settings.LastRun != settings.Version)
                settings.LastRun = settings.Version;
        }
        catch (Exception ex)
        {
            Logger.Log($"Failed to load: {ex.Message}\r\n{ex.StackTrace}");
            harmony?.UnpatchAll();
            return;
        }

        return;
    }

    public void OnModUnload()
    {
    }

    private static void LogDisplayInfo()
    {
        Logger.Log($"Display Count: {Display.displays.Length}");

        List<DisplayInfo> displays = [];
        Screen.GetDisplayLayout(displays);

        for (int i = 0; i < displays.Count; i++)
        {
            var display = displays[i];
            Logger.LogDebug($"Display {i} ({display.name}): {display.width}x{display.height} @ {display.refreshRate} Hz");
        }
    }

    private static void SceneLoaded(Scene s, LoadSceneMode mode)
    {
        Logger.Log($"Scene Loaded! {s.name}");
        Screen.fullScreen = (s.name == "MainMenu" && userPrefFullScr);
    }
}

public class CoroutineRunner : MonoBehaviour { }