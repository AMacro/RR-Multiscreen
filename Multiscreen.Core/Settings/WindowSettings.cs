using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Multiscreen.Settings;

public class WindowSettings : ICloneable<WindowSettings>
{
    // todo: check latest code for existing enums
    public enum Positions
    {
        Default,
        RestoreLast,
        Custom,
        LowerLeft,
        LowerRight,
        UpperLeft,
        UpperRight,
        Center,
        CenterRight
    }

    public enum Sizing
    {
        Default,
        RestoreLast,
        Custom
    }

    public string WindowName;
    public string DeviceId;
    public Positions PositionMode = Positions.RestoreLast;
    public Sizing SizeMode = Sizing.RestoreLast;
    public Vector2 Position;
    public Vector2Int Size;
    public bool Shown;

    public WindowSettings Clone()
    {
        return new WindowSettings
        {
            WindowName = WindowName,
            DeviceId = DeviceId,
            PositionMode = PositionMode,
            Position = Position,
            Size = Size,
            Shown = Shown,
        };
    }
}
