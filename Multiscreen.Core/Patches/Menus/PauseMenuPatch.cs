using HarmonyLib;
using Multiscreen.Util;
using System;
using UI.Windows;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Menus;

[HarmonyPatch(typeof(PauseMenu))]
public class PauseMenuPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PauseMenu), nameof(PauseMenu._Quit))]
    private static void _Quit()
    {
        Logger.LogDebug($"_Quit()");

        WindowUtils.ReturnAllWindowsToMain();
    }

}
