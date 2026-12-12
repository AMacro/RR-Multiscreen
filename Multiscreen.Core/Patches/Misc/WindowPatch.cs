using HarmonyLib;
using Multiscreen.Util;
using UI.Common;
using UI.Windows;
using UnityEngine.InputSystem;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;
using Multiscreen.Displays;

namespace Multiscreen.Patches.Misc;

[HarmonyPatch(typeof(Window))]
public class WindowPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Window), nameof(Window.OnPointerDown))]
    private static void OnPointerDown(Window __instance)
    {
        //force Input to be refreshed
        Keyboard.current.altKey.ReadValue();

        if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
        {
            int currentDisplay = __instance.GetDisplayForWindow();
            int nextDisplay = (currentDisplay + 1) % GameDisplayManager.DisplayCount;

            __instance.SetDisplay(nextDisplay);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Window), nameof(Window.Start))]
    private static void Start(Window __instance) 
    {
        __instance.SetupWindow();
    }

}
