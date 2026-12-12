using Game.Settings;
using HarmonyLib;
using Multiscreen.Displays;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UI.Tooltips;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Misc;

[HarmonyPatch]
public static class UIToolTipControllerPatch
{
    private static readonly MethodInfo InputMousePosition = AccessTools.PropertyGetter(typeof(Input), nameof(Input.mousePosition));
    private static readonly MethodInfo MultiscreenSetToolTip = AccessTools.Method(typeof(UIToolTipControllerPatch), nameof(SetScreenForTooltip));

    /// <summary>
    /// Remove the call to Input.mousePosition and replace it with a call to SetScreenForTooltip, which calculates the relative mouse position and updates the tooltip canvas display and scale settings based on the current screen.
    /// </summary>
    
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(UITooltipController), nameof(UITooltipController.ProcessUITooltip))]
    [HarmonyPatch(typeof(UITooltipController), nameof(UITooltipController.UpdateCallout))]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var codeMatcher = new CodeMatcher(instructions, generator);

        codeMatcher.MatchStartForward
        (
            new CodeMatch(OpCodes.Call, InputMousePosition)
        )
        .ThrowIfNotMatch("Failed to find Input.mousePosition call in UITooltipController.ProcessUITooltip")
        .Set(OpCodes.Call, MultiscreenSetToolTip);

        return codeMatcher.Instructions();
    }

    /// <summary>
    /// Calculates the relative mouse position and updates the tooltip canvas display and scale settings based on the
    /// current screen.
    /// </summary>
    /// <remarks>If the shared UITooltipController or its canvas is not available, the tooltip display
    /// settings are not updated.</remarks>
    /// <returns>The relative mouse position as a Vector3.</returns>
    private static Vector3 SetScreenForTooltip()
    {
        Vector3 rel = Display.RelativeMouseAt(Input.mousePosition);
        int displayIndex = (int)rel.z;

        //Logger.LogDebug(() => $"SetScreenForTooltip() Raw pos: {Input.mousePosition}, Relative pos: {rel}");

        if (UITooltipController.Shared == null || UITooltipController.Shared.canvas == null)
            return rel;

        // TODO: Does this need to look at the game display? The displayIndex is coming from the mouse position
        var display = GameDisplayManager.GetByUnityDisplay(displayIndex);
        float scale = 1f;
        
        if (display != null)
            if (display.IsMainDisplay)
                scale = CanvasSettingsApplicator.EffectiveCanvasScale;
            else if (display.Settings != null)
                scale = display.Settings.Scale;

        //Logger.LogDebug(() => $"SetScreenForTooltip() Setting targetDisplay to {displayIndex}");
        UITooltipController.Shared.canvas.targetDisplay = displayIndex;
        UITooltipController.Shared.canvas.scaleFactor = scale;

        return rel;
    }
}
