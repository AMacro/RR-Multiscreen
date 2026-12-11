using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Multiscreen.Patches.Misc;

[HarmonyPatch]
public static class EventDispatchMultiDisplayPatch
{
    public struct SavedEventState
    {
        public bool Modified;
        public Vector2 Position;
        public Vector2 PressPosition;
        public int DisplayIndex;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PointerInputModule), "ProcessMove", new[] { typeof(PointerEventData) })]
    [HarmonyPatch(typeof(PointerInputModule), "ProcessDrag", new[] { typeof(PointerEventData) })]
    private static void PointerEventPrefix(PointerEventData pointerEvent, out SavedEventState __state)
    {
        __state = Translate(pointerEvent);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PointerInputModule), "ProcessMove", new[] { typeof(PointerEventData) })]
    [HarmonyPatch(typeof(PointerInputModule), "ProcessDrag", new[] { typeof(PointerEventData) })]
    private static void PointerEventPostfix(PointerEventData pointerEvent, SavedEventState __state)
    {
        Restore(pointerEvent, __state);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(StandaloneInputModule), "ProcessMousePress", new[] { typeof(PointerInputModule.MouseButtonEventData) })]
    private static void MousePressPrefix(PointerInputModule.MouseButtonEventData data, out SavedEventState __state)
    {
        __state = Translate(data?.buttonData);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(StandaloneInputModule), "ProcessMousePress", new[] { typeof(PointerInputModule.MouseButtonEventData) })]
    private static void MousePressPostfix(PointerInputModule.MouseButtonEventData data, SavedEventState __state)
    {
        Restore(data?.buttonData, __state);
    }

    private static SavedEventState Translate(PointerEventData eventData)
    {
        SavedEventState state = default;
        if (eventData == null)
            return state;

        Vector3 rel = Display.RelativeMouseAt(eventData.position);
        int targetDisplay = (int)rel.z;

        if (rel != Vector3.zero && targetDisplay > 0)
        {
            state.Modified = true;
            state.Position = eventData.position;
            state.PressPosition = eventData.pressPosition;
            state.DisplayIndex = eventData.displayIndex;

            eventData.position = new Vector2(rel.x, rel.y);
            eventData.displayIndex = targetDisplay;

            Vector3 relPress = Display.RelativeMouseAt(eventData.pressPosition);
            if (relPress != Vector3.zero && (int)relPress.z == targetDisplay)
            {
                eventData.pressPosition = new Vector2(relPress.x, relPress.y);
            }
        }
        return state;
    }

    private static void Restore(PointerEventData eventData, SavedEventState state)
    {
        if (!state.Modified || eventData == null) return;

        eventData.position = state.Position;
        eventData.pressPosition = state.PressPosition;
        eventData.displayIndex = state.DisplayIndex;
    }
}

