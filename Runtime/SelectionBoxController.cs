using System;
using UnityEngine;

using MUD.Modules.Box;
using MUD.Modules.Pointer;
namespace MUD.Modules.SelectionBox
{
    public sealed class SelectionBoxController
    {
        public float DragThresholdPixels { get; set; } = 4f;
        public BoxSpace Space { get; set; } = BoxSpace.Screen;
        /// <summary>Screen → world XZ. Return null when the screen point cannot be mapped.</summary>
        public Func<Vector2, Vector2?> ScreenToWorldPoint { get; set; }

        public BoxRectData Current { get; private set; } = BoxRectData.Hidden;
        public bool IsDragging => Current.State == BoxState.Dragging;
        public int ActivePointerId { get; private set; } = int.MinValue;

        public event Action<BoxRectData> Changed;
        public event Action<BoxRectData> Confirmed;
        public event Action<BoxRectData> Cancelled;

        private Vector2 _startScreen;
        private bool _hasActivePointer;

        public void Reset()
        {
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            SetCurrent(BoxRectData.Hidden);
        }

        public void Cancel()
        {
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            if (Current.State == BoxState.Hidden) return;
            var rect = Current;
            rect.State = BoxState.Cancelled;
            SetCurrent(rect);
            Cancelled?.Invoke(Current);
            SetCurrent(BoxRectData.Hidden);
        }

        public void Tick(IPointerSource source)
        {
            if (source == null) return;
            if (source.TryGetPointer(out var pointer))
                Feed(pointer);
        }

        public void Feed(in PointerSnapshot pointer)
        {
            if (!pointer.IsPresent)
            {
                if (_hasActivePointer) Cancel();
                return;
            }

            if (pointer.CancelRequested)
            {
                if (_hasActivePointer || Current.State == BoxState.Dragging)
                    Cancel();
                return;
            }

            if (!_hasActivePointer)
            {
                if (pointer.IsDown)
                {
                    _hasActivePointer = true;
                    ActivePointerId = pointer.PointerId;
                    _startScreen = pointer.ScreenPosition;
                    // stay hidden until threshold passed
                }
                return;
            }

            if (pointer.PointerId != ActivePointerId)
            {
                // Ignore other pointers by default (primary pointer only).
                return;
            }

            var endScreen = pointer.ScreenPosition;
            var delta = endScreen - _startScreen;
            bool passedThreshold = delta.sqrMagnitude >= DragThresholdPixels * DragThresholdPixels;

            if (pointer.IsUp)
            {
                if (Current.State == BoxState.Dragging || passedThreshold)
                {
                    var finalRect = BuildRect(_startScreen, endScreen, BoxState.Confirmed, pointer.PointerId);
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    SetCurrent(finalRect);
                    if (finalRect.IsVisible) Confirmed?.Invoke(Current);
                }
                else
                {
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    SetCurrent(BoxRectData.Hidden);
                }
                return;
            }

            if (pointer.IsHeld || pointer.IsDown)
            {
                if (Current.State == BoxState.Dragging || passedThreshold)
                {
                    var dragging = BuildRect(_startScreen, endScreen, BoxState.Dragging, pointer.PointerId);
                    SetCurrent(dragging);
                }
            }
        }

        private BoxRectData BuildRect(Vector2 startScreen, Vector2 endScreen, BoxState state, int pointerId)
        {
            if (Space != BoxSpace.WorldXZ)
                return BoxRectData.FromPoints(startScreen, endScreen, BoxSpace.Screen, state, pointerId);

            if (ScreenToWorldPoint == null) return BoxRectData.Hidden;
            var ws = ScreenToWorldPoint(startScreen);
            var we = ScreenToWorldPoint(endScreen);
            if (!ws.HasValue || !we.HasValue) return BoxRectData.Hidden;
            return BoxRectData.FromPoints(ws.Value, we.Value, BoxSpace.WorldXZ, state, pointerId);
        }

        private void SetCurrent(BoxRectData value)
        {
            Current = value;
            Changed?.Invoke(Current);
        }
    }
}

