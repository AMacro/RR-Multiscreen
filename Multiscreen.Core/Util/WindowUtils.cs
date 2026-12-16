using UI.Windows;
using UnityEngine;
using UnityEngine.UI;

namespace Multiscreen.Util;
public static class WindowUtils
{
    public static void SetDisplay(this Component targetWindow, bool secondary)
    {
        if (targetWindow == null)
        {
            return;
        }

        Logger.LogVerbose($"SetDisplay({targetWindow?.name}, {secondary})\r\n\tCurrent Transform: {targetWindow?.transform?.name}\r\n\tCurrent Transform Parent: {targetWindow?.transform?.parent?.name}");

        GameObject newParent = null;
        GameObject undockParent = GameObject.Find(Multiscreen.UNDOCK);
        GameObject modalParent = GameObject.Find(Multiscreen.MODALS);

        if (undockParent != null)
            Logger.LogDebug($"SetDisplay: Found undockParent");
        if (modalParent != null)
            Logger.LogDebug($"SetDisplay: Found modalParent");

        if (secondary == true && undockParent != null)
        {
            newParent = undockParent;
        }
        else
        {
            newParent = modalParent;
        }

        if (newParent != null)
        {
            Logger.LogDebug($"SetDisplay({targetWindow?.name}, {secondary}) New parent: {newParent.name}");
            targetWindow.transform.SetParent(newParent.transform, false);
            targetWindow.transform.localScale = Vector3.one;

            Window win = targetWindow.GetComponentInChildren<Window>();
            win?.ClampToParentBounds();
        }
    }

    public static void ToggleDisplay(this Component targetWindow) 
    {
        Logger.LogDebug($"ToggleDisplay({targetWindow?.name}) Current parent: \"{targetWindow.transform.parent.name}\"");

        if (targetWindow.transform.parent.name == Multiscreen.UNDOCK)
        {
            targetWindow.SetDisplay(false);
        }
        else if (targetWindow.transform.parent.name == Multiscreen.MODALS)
        {
            targetWindow.SetDisplay(true);
        }

        Window win = targetWindow.GetComponentInChildren<Window>();
        win.ClampToParentBounds();
    }

    public static void UpdateScale(float scale)
    {
        GameObject undockParent = GameObject.Find(Multiscreen.UNDOCK);

        if (undockParent == null)
            return;

        undockParent.GetComponent<CanvasScaler>().scaleFactor = scale;
    }
}
