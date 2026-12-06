using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>
    /// Axis-aligned rect. In <see cref="SelectionBoxSpace.Screen"/>: pixels, origin bottom-left.
    /// In <see cref="SelectionBoxSpace.WorldXZ"/>: world units on the XZ plane (Rect.x→X, Rect.y→Z).
    /// </summary>
    public struct SelectionBoxRectData
    {
        public SelectionBoxState State;
        public SelectionBoxSpace Space;
        public Rect Rect;
        public int PointerId;

        /// <summary>Only Dragging and Confirmed states are rendered.</summary>
        public bool IsVisible => State == SelectionBoxState.Dragging || State == SelectionBoxState.Confirmed;

        public static SelectionBoxRectData Hidden => default;

        public static SelectionBoxRectData FromPoints(Vector2 start, Vector2 end, SelectionBoxSpace space, SelectionBoxState state, int pointerId = -1)
        {
            var min = Vector2.Min(start, end);
            var max = Vector2.Max(start, end);
            return new SelectionBoxRectData
            {
                State = state,
                Space = space,
                Rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y),
                PointerId = pointerId,
            };
        }
    }
}
