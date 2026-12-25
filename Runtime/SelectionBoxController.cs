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

        /// <summary>Snap screen positions to this pixel grid. 0 disables snapping.</summary>
        public float SnapStep { get; set; }
        /// <summary>Viewport used for edge auto-scroll, in screen pixels. A zero rect disables it.</summary>
        public Rect Viewport { get; set; }
        public float EdgeScrollMargin { get; set; } = 32f;
        public float AutoScrollSpeed { get; set; } = 600f;
        /// <summary>Scroll velocity (pixels/second) while the pointer is near the viewport edge. The host applies it.</summary>
        public Vector2 AutoScrollVelocity { get; private set; }

        public BoxRectData Current { get; private set; } = BoxRectData.Hidden;
        public bool IsDragging => Current.State == BoxState.Dragging;
        /// <summary>True while the active pointer started its press with Shift or Ctrl held.</summary>
        public bool Additive { get; private set; }
        public int ActivePointerId { get; private set; } = int.MinValue;

        public event Action<BoxRectData> Changed;
        public event Action<BoxRectData> Confirmed;
        public event Action<BoxRectData> Cancelled;
        /// <summary>Raised on release when the drag never passed the threshold (a click).</summary>
        public event Action<Vector2> Clicked;

        private Vector2 _startScreen;
        private Vector2? _startWorld;
        private bool _hasActivePointer;

        public void Reset()
        {
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            Additive = false;
            AutoScrollVelocity = Vector2.zero;
            SetCurrent(BoxRectData.Hidden);
        }

        public void Cancel()
        {
            _hasActivePointer = false;
            ActivePointerId = int.MinValue;
            Additive = false;
            AutoScrollVelocity = Vector2.zero;
            // Only an in-progress drag is cancelled. A press that never crossed the drag
            // threshold, or a Confirmed box left resting by the previous gesture, must not
            // be discarded here: losing a press (or disabling the driver mid-press) should
            // not wipe a confirmed selection.
            if (Current.State != BoxState.Dragging) return;
            var rect = Current;
            rect.State = BoxState.Cancelled;
            SetCurrent(rect);
            Cancelled?.Invoke(Current);
            SetCurrent(BoxRectData.Hidden);
        }

        public void Tick(IPointerSource source)
        {
            if (source == null || !source.TryGetPointer(out var pointer))
            {
                Feed(PointerSnapshot.None);
                return;
            }
            Feed(pointer);
        }

        public void Feed(in PointerSnapshot pointer)
        {
            if (!pointer.IsPresent)
            {
                if (_hasActivePointer) Cancel();
                AutoScrollVelocity = Vector2.zero;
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
                if (!pointer.IsDown) return;
                _hasActivePointer = true;
                ActivePointerId = pointer.PointerId;
                _startScreen = Snap(pointer.ScreenPosition);
                // Anchor the start in world space once: if the camera moves mid-drag
                // (edge auto-scroll, user pan) the selection must not drift with it.
                if (Space == BoxSpace.WorldXZ && ScreenToWorldPoint != null)
                    _startWorld = ScreenToWorldPoint(_startScreen);
                else
                    _startWorld = null;
                Additive = (pointer.Modifiers & (PointerModifiers.Shift | PointerModifiers.Ctrl)) != 0;
                // stay hidden until threshold passed; fall through so a source that reports
                // down and up in the same snapshot still completes the gesture.
            }

            if (pointer.PointerId != ActivePointerId)
            {
                // Ignore other pointers by default (primary pointer only).
                return;
            }

            if (!pointer.IsDown && !pointer.IsHeld && !pointer.IsUp)
            {
                // The active pointer vanished without an up/cancel (device lost, source gap).
                Cancel();
                return;
            }

            var endScreen = Snap(pointer.ScreenPosition);
            AutoScrollVelocity = ComputeScrollVelocity(endScreen);
            var delta = endScreen - _startScreen;
            bool passedThreshold = delta.sqrMagnitude >= DragThresholdPixels * DragThresholdPixels;

            if (pointer.IsUp)
            {
                if (Current.State == BoxState.Dragging || passedThreshold)
                {
                    var finalRect = BuildRect(_startScreen, endScreen, BoxState.Confirmed, pointer.PointerId);
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    AutoScrollVelocity = Vector2.zero;
                    SetCurrent(finalRect);
                    if (finalRect.IsVisible) Confirmed?.Invoke(Current);
                }
                else
                {
                    _hasActivePointer = false;
                    ActivePointerId = int.MinValue;
                    AutoScrollVelocity = Vector2.zero;
                    SetCurrent(BoxRectData.Hidden);
                    Clicked?.Invoke(endScreen);
                }
                Additive = false;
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

        private Vector2 Snap(Vector2 p)
        {
            if (SnapStep <= 0.0001f) return p;
            return new Vector2(Mathf.Round(p.x / SnapStep) * SnapStep, Mathf.Round(p.y / SnapStep) * SnapStep);
        }

        private Vector2 ComputeScrollVelocity(Vector2 p)
        {
            if (Viewport.width <= 0f || Viewport.height <= 0f || AutoScrollSpeed <= 0f) return Vector2.zero;
            float margin = Mathf.Max(1f, EdgeScrollMargin);
            float x = p.x < Viewport.xMin + margin ? -1f : p.x > Viewport.xMax - margin ? 1f : 0f;
            float y = p.y < Viewport.yMin + margin ? -1f : p.y > Viewport.yMax - margin ? 1f : 0f;
            return new Vector2(x, y) * AutoScrollSpeed;
        }

        private BoxRectData BuildRect(Vector2 startScreen, Vector2 endScreen, BoxState state, int pointerId)
        {
            if (Space != BoxSpace.WorldXZ)
                return BoxRectData.FromPoints(startScreen, endScreen, BoxSpace.Screen, state, pointerId);

            if (ScreenToWorldPoint == null) return BoxRectData.Hidden;
            var ws = _startWorld ?? ScreenToWorldPoint(startScreen);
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
