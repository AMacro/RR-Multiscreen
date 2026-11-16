using HarmonyLib;
using Multiscreen.Util;
using UI.Map;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Windows;

[HarmonyPatch(typeof(MapWindow))]
public static class MapWindowPatch
{
    //todo: is this still needed with settings restore?
    //[HarmonyPrefix]
    //[HarmonyPatch(typeof(MapWindow), nameof(MapWindow.Start))]
    //private static bool Start(MapWindow __instance)
    //{
    //    Logger.LogTrace($"MapWindow.Start() {__instance.name}");
    //    __instance.SetDisplay(1); //todo: read from settings
    //    __instance._window?.ClampToParentBounds(); //todo: is clamping required if a setting is used to restore the position?
        
    //    return true;
    //}

    [HarmonyPrefix]
    [HarmonyPatch(typeof(MapWindow), nameof(MapWindow.OnZoom))]
    private static void OnZoom(float delta, Vector2 viewportNormalizedPoint)
    {
        Logger.LogVerbose($"MapWindow.OnZoom({delta}, {viewportNormalizedPoint})");
    }
    
}