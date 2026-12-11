using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UI.Windows;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Misc;

[HarmonyPatch]
public static class WindowManagerGetWindow_Patch
{
    // Generic helper method
    private static readonly MethodInfo HelperGenericDef =
           AccessTools.Method(typeof(WindowManagerGetWindow_Patch), nameof(GetWindowDockedOrUndocked));

    // Generic target methods to find/patch calls to
    private static readonly MethodInfo GetWindowGenericDef = typeof(WindowManager)
        .GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .FirstOrDefault(m => m.Name == nameof(WindowManager.GetWindow) && m.IsGenericMethodDefinition);
    private static readonly MethodInfo BuilderBaseGenericDef = typeof(BuilderWindowBase<>).GetProperty("Shared", BindingFlags.Public | BindingFlags.Static)?.GetGetMethod();

    private static GameObject undockParent;

    private static HashSet<Assembly> patchedAssemblies = new();

    public static IEnumerable<MethodBase> TargetMethods()
    {
        var targetAssemblies = GetTargetAssemblies();

        foreach (var assembly in targetAssemblies)
            patchedAssemblies.Add(assembly);

        var types = targetAssemblies
                   .SelectMany(SafeGetTypes);

        var candidateMethods = GetCandidateMethods(types);

        return candidateMethods.Where(CallsGetWindow);
    }

    /// <summary>
    /// Gets all assemblies that reference WindowManager's assembly, except for Multiscreen/current assembly.
    /// </summary>
    /// <returns>All assemblies that reference the WindowManager assembly, except for Multiscreen/current assembly.</returns>
    private static IEnumerable<Assembly> GetTargetAssemblies()
    {
        // Find all assemblies that reference WindowManager
        Assembly targetAssembly = typeof(WindowManager).Assembly;
        string targetAssemblyName = targetAssembly.GetName().Name;
        Assembly myAssembly = Assembly.GetExecutingAssembly();

        return AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && a != myAssembly)
            .Where(a => a == targetAssembly ||
                        a.GetReferencedAssemblies().Any(r => r.Name == targetAssemblyName));
    }

    /// <summary>
    /// Safely gets types from an assembly, handling ReflectionTypeLoadException
    /// that occurs when some types reference missing dependencies (common after
    /// Unity engine updates).
    /// </summary>
    public static IEnumerable<Type> SafeGetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            Logger.LogDebug($"ReflectionTypeLoadException in assembly {assembly.FullName}, returning {ex.Types.Count(t => t != null)} of {ex.Types.Length} types");
            return ex.Types.Where(t => t != null);
        }
        catch (Exception ex)
        {
            Logger.LogDebug($"Exception loading types from assembly {assembly.FullName}: {ex.Message}");
            return Enumerable.Empty<Type>();
        }
    }

    /// <summary>
    /// Checks all methods in the given types and returns those that are not abstract, not generic method definitions, and have a method body.
    /// </summary>
    /// <param name="types">The types to check for candidate methods.</param>
    /// <returns>An enumerable of candidate methods.</returns>
    private static IEnumerable<MethodBase> GetCandidateMethods(IEnumerable<Type> types)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance |
                   BindingFlags.Static | BindingFlags.NonPublic |
                   BindingFlags.DeclaredOnly;

        return types
               .Where(t => !t.IsGenericTypeDefinition)
               .SelectMany(t => t.GetMethods(flags).Cast<MethodBase>()
               .Concat(t.GetConstructors(flags)))
               .Where(m => !m.IsAbstract && !m.IsGenericMethodDefinition && m.HasMethodBody());
    }

    /// <summary>
    /// Checks a given method to see if it calls WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared.
    /// </summary>
    /// <param name="method">Method to be checked</param>
    /// <returns>True if the method calls WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared, otherwise false.</returns>
    private static bool CallsGetWindow(MethodBase method)
    {
        try
        {
            var instructions = PatchProcessor.ReadMethodBody(method);

            foreach (var instruction in instructions)
            {
                if ((instruction.Key == OpCodes.Call || instruction.Key == OpCodes.Callvirt) &&
                     instruction.Value is MethodInfo calledMethod && TryGetWindowCall(calledMethod, out var windowType, out var isInstanceCall))
                {
                    Logger.LogDebug(() => $"CallsGetWindow() Method {method.DeclaringType?.FullName}.{method.Name} calls {calledMethod.Name}<{windowType?.Name}>.Shared");
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Error analysing method {method.DeclaringType?.FullName}.{method?.Name}: {ex.Message}");
        }
        return false;
    }

    /// <summary>
    /// Checks if the called method is either WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared, and extracts the generic type T and whether it's an instance call.
    /// </summary>
    /// <param name="calledMethod">The method being called</param>
    /// <param name="windowType">The generic type T of the window, if the method is a WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared call, otherwise null</param>
    /// <param name="isInstanceCall">True if the call is an instance call, false if it's a static call</param>
    /// <returns>True if the called method is either WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared, otherwise false</returns>
    private static bool TryGetWindowCall(MethodInfo calledMethod, out Type windowType, out bool isInstanceCall)
    {
        windowType = null;
        isInstanceCall = false;

        if (calledMethod.MetadataToken == GetWindowGenericDef.MetadataToken &&
            calledMethod.Module == GetWindowGenericDef.Module)
        {
            windowType = calledMethod.GetGenericArguments()[0];
            isInstanceCall = true;
            return true;
        }

        if (BuilderBaseGenericDef != null &&
            calledMethod.MetadataToken == BuilderBaseGenericDef.MetadataToken &&
            calledMethod.Module == BuilderBaseGenericDef.Module)
        {
            windowType = calledMethod.DeclaringType.GetGenericArguments()[0];
            isInstanceCall = false;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Checks for methods that call WindowManager.GetWindow<T>() or BuilderWindowBase<T>.Shared in the given assembly, and patches them to call GetWindowDockedOrUndocked<T>().
    /// Assemblies are only patched once and dynamic assemblies are ignored.
    /// </summary>
    /// <param name="assembly">The assembly to be checked and patched</param>
    public static void PatchIfRequiered(Assembly assembly)
    {
        if (assembly == null || assembly.IsDynamic || !patchedAssemblies.Add(assembly) || assembly == Assembly.GetExecutingAssembly())
            return;

        if (assembly.GetReferencedAssemblies().Any(r => r.Name == typeof(WindowManager).Assembly.GetName().Name))
        {
            Logger.LogDebug($"Patching assembly {assembly.FullName} for WindowManager.GetWindow<T>() calls");
            var candidateMethods = GetCandidateMethods(SafeGetTypes(assembly));
            var targetMethods = candidateMethods.Where(CallsGetWindow);

            foreach (var method in targetMethods)
            {
                try
                {
                    Logger.Log($"Patching method {method.DeclaringType?.FullName}.{method.Name}");
                    Multiscreen.harmony.Patch(method, transpiler: new HarmonyMethod(typeof(WindowManagerGetWindow_Patch), nameof(Transpiler)));
                }
                catch (Exception ex)
                {
                    Logger.Log($"Error patching method {method.DeclaringType?.FullName}.{method.Name}: {ex.Message}");
                }
            }
        }
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) &&
                instruction.operand is MethodInfo calledMethod && TryGetWindowCall(calledMethod, out var windowType, out var isInstanceCall))
            {
                MethodInfo closedHelper = HelperGenericDef.MakeGenericMethod(windowType);

                if (isInstanceCall)
                {
                    // Pop the WindowManger instance off the stack before calling the static helper method
                    yield return new CodeInstruction(OpCodes.Pop) { labels = instruction.labels };
                    yield return new CodeInstruction(OpCodes.Call, closedHelper);
                }
                else
                {
                    // Static call, just replace the call with the helper method
                    yield return new CodeInstruction(OpCodes.Call, closedHelper) { labels = instruction.labels };
                }

                continue;
            }
            yield return instruction;
        }
    }

    /// <summary>
    /// Checks the undocked windows first for a window of type T, and if not found, falls back to the original WindowManager.GetWindow<T>() method.
    /// </summary>
    /// <typeparam name="T">The type of the window to retrieve</typeparam>
    /// <returns>The window of type T, either from the undocked windows or from the WindowManager/docked windows</returns>
    public static T GetWindowDockedOrUndocked<T>()
    {
        Logger.LogVerbose($"GetWindowDockedOrUndocked<{typeof(T)}>()");

        if (undockParent == null)
            undockParent = GameObject.Find(Multiscreen.UNDOCK);

        if (undockParent != null)
        {
            foreach (Transform child in undockParent.transform)
            {
                var component = child.GetComponent<T>();
                if (component != null)
                    return component;
            }
        }

        Logger.LogVerbose($"GetWindowDockedOrUndocked<{typeof(T)}>() Not found, passing to WindowManager!");
        return WindowManager.Shared.GetWindow<T>();
    }
}