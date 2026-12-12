using Multiscreen.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace Multiscreen.Displays;
public class GameDisplayInfo
{
    public int UnityDisplayIndex { get; set; }
    public string DeviceId { get; set; }
    public bool IsMainDisplay { get; set; }
    public GameObject DockContainer { get; set; }
    public CanvasScaler CanvasScaler { get; set; }
    public RawImage Background { get; set; }
    public DisplaySettings Settings { get; set; }
}
