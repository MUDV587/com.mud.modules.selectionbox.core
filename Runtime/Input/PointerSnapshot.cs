using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    public struct PointerSnapshot
    {
        public int PointerId;
        public Vector2 ScreenPosition;
        public bool IsPresent;
        public bool IsDown;
        public bool IsHeld;
        public bool IsUp;
        public PointerDeviceType DeviceType;
        public bool CancelRequested;

        public static PointerSnapshot None => default;
    }
}
