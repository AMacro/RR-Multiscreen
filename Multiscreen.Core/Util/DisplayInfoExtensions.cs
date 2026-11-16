using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Multiscreen.Util;

public static class DisplayInfoExtensions
{
    private static readonly AccessTools.StructFieldRef<DisplayInfo, ulong> HandleAccessor =
        AccessTools.StructFieldRefAccess<DisplayInfo, ulong>("handle");

    /// <summary>
    /// An extension method to safely read the internal 'handle' field of a DisplayInfo struct.
    /// </summary>
    public static ulong GetHandle(this ref DisplayInfo displayInfo)
    {
        return HandleAccessor(ref displayInfo);
    }
}
