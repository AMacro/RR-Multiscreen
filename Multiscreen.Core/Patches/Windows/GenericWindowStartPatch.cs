using HarmonyLib;
using Multiscreen.Util;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System;
using UI.Windows;
using UnityEngine;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Patches.Windows;

//[HarmonyPatch]
//public static class GenericWindowStartPatch
//{
//    public static IEnumerable<MethodBase> TargetMethods()
//    {
//        try
//        {
//            Logger.Log("Beginning TargetMethods() in GenericWindowStartPatch");

//            var types = GenericWindowInstanceHelper.GetWindowTypesToPatch();
//            if (types == null)
//            {
//                Logger.Log("GetWindowTypes() returned null");
//                return [];
//            }

//            Logger.Log($"Found {types.Count()} window types to patch");

//            var methods = new List<MethodBase>();
//            foreach (var type in types)
//            {
//                try
//                {
//                    var methodForType = GenericWindowStartHelper.GetMethodToPatch(type);
//                    if (methodForType != null)
//                        methods.Add(methodForType);
//                }
//                catch (Exception ex)
//                {
//                    Logger.Log($"Error getting methods for type {type.Name}: {ex.Message}");
//                }
//            }

//            Logger.Log($"Found {methods.Count} methods to patch");
//            Logger.LogDebug(() =>
//            {
//                StringBuilder sb = new();

//                sb.AppendLine($"GenericWindowStartPatch Found {methods?.Count} methods to patch");

//                foreach (var method in methods)
//                    sb.AppendLine($"Will patch: {method?.DeclaringType?.Name}.{method?.Name}");

//                return sb.ToString();
//            });

//            return methods;
//        }
//        catch (Exception ex)
//        {
//            Logger.Log($"Critical error in TargetMethods: {ex.Message}\n{ex.StackTrace}");
//            return null;
//        }
//    }

//    public static void Postfix(MethodBase __originalMethod, Component __instance)
//    {
//        var windowType = __originalMethod?.DeclaringType;
//        Logger.LogDebug($"GenericWindowStartPatch.Postfix() {__originalMethod?.Name} called {windowType}, instance: {__instance != null}");

//        if (windowType == null)
//            return;

//        Window window = __instance.gameObject.GetComponent<Window>();
//        WindowUtils.ApplyStartupPosition(window, windowType?.Name);
//    }
//}

//public static class GenericWindowStartHelper
//{

//    public static MethodBase GetMethodToPatch(Type type)
//    {

//        var allMethods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

//        Logger.LogDebug(() =>
//        {
//            StringBuilder builder = new();
//            builder.AppendLine($"GenericWindowStartHelper Methods for type {type.Name}:");
//            foreach (var method in allMethods)
//                builder.AppendLine($"\t{method.Name}");

//            return builder.ToString();
//        });

//        var method = allMethods.FirstOrDefault(p => p.Name.Equals("start", StringComparison.OrdinalIgnoreCase)) ??
//                     allMethods.FirstOrDefault(p => p.Name.Equals("awake", StringComparison.OrdinalIgnoreCase));

//        return method;
//    }
//}   