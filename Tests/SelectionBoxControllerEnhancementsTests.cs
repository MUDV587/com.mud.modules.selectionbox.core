using NUnit.Framework;
using UnityEngine;
using MUD.Modules.Box;
using MUD.Modules.Pointer;

namespace MUD.Modules.SelectionBox.Tests
{
    public sealed class SelectionBoxControllerEnhancementsTests
    {
        private sealed class NoPointerSource : IPointerSource
        {
            public bool TryGetPointer(out PointerSnapshot pointer)
            {
                pointer = PointerSnapshot.None;
                return false;
            }
        }

        private static PointerSnapshot Down(Vector2 p, PointerModifiers mods = PointerModifiers.None)
            => new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = p, Modifiers = mods };

        private static PointerSnapshot Held(Vector2 p, PointerModifiers mods = PointerModifiers.None)
            => new PointerSnapshot { IsPresent = true, IsHeld = true, PointerId = 1, ScreenPosition = p, Modifiers = mods };

        private static PointerSnapshot Up(Vector2 p)
            => new PointerSnapshot { IsPresent = true, IsUp = true, PointerId = 1, ScreenPosition = p };

        [Test]
        public void Additive_Is_Captured_On_Press_And_Cleared_On_Release()
        {
            var c = new SelectionBoxController();
            c.Feed(Down(new Vector2(10f, 10f), PointerModifiers.Shift));
            Assert.IsTrue(c.Additive);

            c.Feed(Held(new Vector2(50f, 50f)));
            c.Feed(Up(new Vector2(50f, 50f)));
            Assert.IsFalse(c.Additive);
        }

        [Test]
        public void Clicked_Fires_For_SubThreshold_Release()
        {
            var c = new SelectionBoxController();
            Vector2 clicked = default;
            int clickedCount = 0, confirmedCount = 0;
            c.Clicked += p => { clicked = p; clickedCount++; };
            c.Confirmed += _ => confirmedCount++;

            c.Feed(Down(new Vector2(10f, 10f)));
            c.Feed(Up(new Vector2(11f, 11f)));

            Assert.AreEqual(1, clickedCount);
            Assert.AreEqual(new Vector2(11f, 11f), clicked);
            Assert.AreEqual(0, confirmedCount);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void SnapStep_Rounds_Drag_Positions()
        {
            var c = new SelectionBoxController { SnapStep = 10f };
            c.Feed(Down(new Vector2(14f, 16f)));
            c.Feed(Held(new Vector2(95f, 96f)));

            Assert.AreEqual(BoxState.Dragging, c.Current.State);
            Assert.AreEqual(Rect.MinMaxRect(10f, 20f, 100f, 100f), c.Current.Rect);
        }

        [Test]
        public void AutoScrollVelocity_Points_To_The_Nearest_Edge()
        {
            var c = new SelectionBoxController
            {
                Viewport = new Rect(0f, 0f, 100f, 100f),
                EdgeScrollMargin = 10f,
                AutoScrollSpeed = 100f,
            };
            c.Feed(Down(new Vector2(50f, 50f)));
            Assert.AreEqual(Vector2.zero, c.AutoScrollVelocity);

            c.Feed(Held(new Vector2(95f, 50f)));
            Assert.AreEqual(new Vector2(100f, 0f), c.AutoScrollVelocity);

            c.Feed(Held(new Vector2(5f, 5f)));
            Assert.AreEqual(new Vector2(-100f, -100f), c.AutoScrollVelocity);
        }

        [Test]
        public void DownAndUp_InOneSnapshot_Clicks_And_ClearsPointer()
        {
            var c = new SelectionBoxController();
            int clicked = 0;
            c.Clicked += _ => clicked++;

            c.Feed(new PointerSnapshot
            {
                IsPresent = true, IsDown = true, IsUp = true, PointerId = 1,
                ScreenPosition = new Vector2(10f, 10f),
            });

            Assert.AreEqual(1, clicked);
            Assert.AreEqual(int.MinValue, c.ActivePointerId);
            Assert.IsFalse(c.IsDragging);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void LostPointer_WithoutUp_CancelsDrag()
        {
            var c = new SelectionBoxController { DragThresholdPixels = 1f };
            bool cancelled = false;
            c.Cancelled += _ => cancelled = true;

            c.Feed(Down(new Vector2(10f, 10f)));
            c.Feed(Held(new Vector2(50f, 50f)));
            Assert.IsTrue(c.IsDragging);

            c.Feed(new PointerSnapshot { IsPresent = true, PointerId = 1, ScreenPosition = new Vector2(50f, 50f) });

            Assert.IsTrue(cancelled);
            Assert.IsFalse(c.IsDragging);
            Assert.AreEqual(int.MinValue, c.ActivePointerId);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void Tick_WithoutPointer_CancelsDrag()
        {
            var c = new SelectionBoxController { DragThresholdPixels = 1f };
            c.Feed(Down(new Vector2(10f, 10f)));
            c.Feed(Held(new Vector2(50f, 50f)));
            Assert.IsTrue(c.IsDragging);

            c.Tick(new NoPointerSource());

            Assert.IsFalse(c.IsDragging);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void Cancel_While_Press_Below_Threshold_Keeps_Resting_Confirmed_Box()
        {
            var c = new SelectionBoxController { DragThresholdPixels = 4f };
            int cancelledCount = 0;
            c.Cancelled += _ => cancelledCount++;

            c.Feed(Down(new Vector2(10f, 10f)));
            c.Feed(Held(new Vector2(60f, 60f)));
            c.Feed(Up(new Vector2(60f, 60f)));
            Assert.AreEqual(BoxState.Confirmed, c.Current.State);

            // New press below the threshold, then the pointer vanishes: the press is dropped
            // but the resting Confirmed box must survive.
            c.Feed(Down(new Vector2(300f, 300f)));
            c.Feed(new PointerSnapshot { IsPresent = false });

            Assert.AreEqual(0, cancelledCount);
            Assert.AreEqual(BoxState.Confirmed, c.Current.State);
            Assert.AreEqual(int.MinValue, c.ActivePointerId);
        }

        [Test]
        public void WorldXZ_Start_Anchor_Does_Not_Drift_When_Camera_Moves()
        {
            var c = new SelectionBoxController { Space = BoxSpace.WorldXZ };
            var cameraOffset = Vector2.zero;
            c.ScreenToWorldPoint = p => p + cameraOffset;

            c.Feed(Down(new Vector2(100f, 100f)));
            c.Feed(Held(new Vector2(150f, 150f)));
            cameraOffset = new Vector2(10f, 0f); // camera moved mid-drag (e.g. edge auto-scroll)
            c.Feed(Held(new Vector2(200f, 200f)));

            Assert.AreEqual(Rect.MinMaxRect(100f, 100f, 210f, 200f), c.Current.Rect);
        }
    }
}
