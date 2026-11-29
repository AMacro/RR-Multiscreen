using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UI.CarInspector;
using UI.Windows;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Windows;

internal static class CarInspectorPatch
{
    internal static void Apply(Harmony harmony)
    {
        var show = AccessTools.DeclaredMethod(typeof(CarInspector), nameof(CarInspector.Show), new[] { typeof(Model.Car) });
        var shownCar = AccessTools.DeclaredMethod(typeof(CarInspector), "ShownCar", Type.EmptyTypes);
        var transpiler = AccessTools.DeclaredMethod(typeof(CarInspectorPatch), nameof(ReplaceSharedLookup));
        var targets = new[] { show, shownCar };

        try
        {
            foreach (var target in targets)
            {
                if (target == null)
                    throw new MissingMethodException("CarInspector.Show(Car) or CarInspector.ShownCar() was not found.");

                FindSharedCall(PatchProcessor.GetOriginalInstructions(target), target);
            }

            var patch = new HarmonyMethod(transpiler) { priority = Priority.Last };
            harmony.Patch(show, transpiler: patch);
            harmony.Patch(shownCar, transpiler: patch);
            Logger.Log("Car Inspector secondary-display lookup patched.");
        }
        catch (Exception ex)
        {
            foreach (var target in targets)
            {
                if (target != null && Harmony.GetPatchInfo(target)?.Transpilers.Any(patch => patch.PatchMethod == transpiler) == true)
                    harmony.Unpatch(target, transpiler);
            }
            Logger.Log($"Car Inspector secondary-display lookup patch skipped: {ex.Message}");
        }
    }

    private static IEnumerable<CodeInstruction> ReplaceSharedLookup(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var code = instructions.ToList();
        // Patch the callers. Mono can share the generic getter across window types.
        FindSharedCall(code, original).operand = AccessTools.DeclaredMethod(typeof(CarInspectorPatch), nameof(ResolveInspector));
        return code;
    }

    private static CodeInstruction FindSharedCall(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var getter = AccessTools.DeclaredPropertyGetter(typeof(BuilderWindowBase<CarInspector>), nameof(BuilderWindowBase<CarInspector>.Shared));
        var matches = instructions.Where(instruction => instruction.Calls(getter)).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException($"CarInspector.{original.Name} has {matches.Length} Shared calls. Expected one.");

        return matches[0];
    }

    private static CarInspector ResolveInspector()
    {
        var undockParent = GameObject.Find(Multiscreen.UNDOCK);
        if (undockParent != null)
        {
            foreach (Transform child in undockParent.transform)
            {
                var inspector = child.GetComponent<CarInspector>();
                if (inspector != null)
                    return inspector;
            }
        }

        return BuilderWindowBase<CarInspector>.Shared;
    }
}
