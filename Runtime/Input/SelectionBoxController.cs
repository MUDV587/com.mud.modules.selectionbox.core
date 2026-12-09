using System;
using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    public sealed class SelectionBoxController
    {
        public float DragThresholdPixels { get; set; } = 4f;
        public SelectionBoxSpace Space { get; set; } = SelectionBoxSpace.Screen;
        /// <summary>Screen → world XZ. Return null when the screen point cannot be mapped.</summary>
        public Func<Vector2, Vector2?> ScreenToWorldPoint { get; set; }

        public SelectionBoxRectData Current { get; private set; } = SelectionBoxRectData.Hidden;
        public bool IsDragging => Current.State == SelectionBoxState.Dragging;
        public int ActivePointerId { get; private set; } = int.MinValue;

        public event Action<SelectionBoxRectData> Changed;
        public event Action<SelectionBoxRectData> Confirmed;
        public event Action<SelectionBoxRectData> Cancelled;

        private Vector2 _startScreen;
        private bool _hasActivePointer;

        public void Reset()
        {
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            SetCurrent(SelectionBoxRectData.Hidden);
        }

        public void Cancel()
        {
            if (Current.State == SelectionBoxState.Hidden) return;
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            var rect = Current;
            rect.State = SelectionBoxState.Cancelled;
            SetCurrent(rect);
            Cancelled?.Invoke(Current);
            SetCurrent(SelectionBoxRectData.Hidden);
        }

        public void Tick(ISelectionBoxInputSource source)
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
                if (_hasActivePointer || Current.State == SelectionBoxState.Dragging)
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
                if (Current.State == SelectionBoxState.Dragging || passedThreshold)
                {
                    var finalRect = BuildRect(_startScreen, endScreen, SelectionBoxState.Confirmed, pointer.PointerId);
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    SetCurrent(finalRect);
                    if (finalRect.IsVisible) Confirmed?.Invoke(Current);
                }
                else
                {
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    SetCurrent(SelectionBoxRectData.Hidden);
                }
                return;
            }

            if (pointer.IsHeld || pointer.IsDown)
            {
                if (Current.State == SelectionBoxState.Dragging || passedThreshold)
                {
                    var dragging = BuildRect(_startScreen, endScreen, SelectionBoxState.Dragging, pointer.PointerId);
                    SetCurrent(dragging);
                }
            }
        }

        private SelectionBoxRectData BuildRect(Vector2 startScreen, Vector2 endScreen, SelectionBoxState state, int pointerId)
        {
            if (Space != SelectionBoxSpace.WorldXZ)
                return SelectionBoxRectData.FromPoints(startScreen, endScreen, SelectionBoxSpace.Screen, state, pointerId);

            if (ScreenToWorldPoint == null) return SelectionBoxRectData.Hidden;
            var ws = ScreenToWorldPoint(startScreen);
            var we = ScreenToWorldPoint(endScreen);
            if (!ws.HasValue || !we.HasValue) return SelectionBoxRectData.Hidden;
            return SelectionBoxRectData.FromPoints(ws.Value, we.Value, SelectionBoxSpace.WorldXZ, state, pointerId);
        }

        private void SetCurrent(SelectionBoxRectData value)
        {
            Current = value;
            Changed?.Invoke(Current);
        }
    }
}

