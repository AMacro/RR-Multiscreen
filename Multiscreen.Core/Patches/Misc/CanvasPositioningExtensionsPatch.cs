using HarmonyLib;
using UI;
using UnityEngine;

namespace Multiscreen.Patches.Misc;

[HarmonyPatch(typeof(CanvasPositioningExtensions))]
public static class CanvasPositioningExtensionsPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(CanvasPositioningExtensions.ScreenToCanvasPosition))]
    private static bool ScreenToCanvasPosition(ref Vector3 __result, Canvas canvas, Vector3 screenPosition)
    {
        var displayIndex = canvas.targetDisplay;
        var display = Display.displays[displayIndex];

        Vector3 viewportPosition = new Vector3(screenPosition.x / (float)display.systemWidth, screenPosition.y / (float)display.systemHeight, 0f);
        __result = canvas.ViewportToCanvasPosition(viewportPosition);
        return false;
    }
}
