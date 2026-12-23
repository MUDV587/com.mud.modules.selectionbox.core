using NUnit.Framework;
using UnityEngine;

using MUD.Modules.Box;
using MUD.Modules.Pointer;
namespace MUD.Modules.SelectionBox.Tests
{
    public sealed class SelectionBoxControllerTests
    {
        private static PointerSnapshot Pointer(Vector2 pos, bool down, bool held, bool up, bool present = true, int id = 1)
            => new PointerSnapshot { PointerId = id, ScreenPosition = pos, IsPresent = present, IsDown = down, IsHeld = held, IsUp = up };

        [Test]
        public void InitialState_IsHidden()
        {
            var c = new SelectionBoxController();
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
            Assert.IsFalse(c.IsDragging);
        }

        [Test]
        public void Reset_ReturnsToHidden()
        {
            var c = new SelectionBoxController { Space = BoxSpace.Screen, DragThresholdPixels = 1f };
            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(50, 0), down: false, held: true, up: false));
            c.Reset();
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
            Assert.IsFalse(c.IsDragging);
        }

        [Test]
        public void Cancel_FromHidden_IsNoOp()
        {
            var c = new SelectionBoxController();
            bool cancelled = false;
            c.Cancelled += _ => cancelled = true;
            c.Cancel();
            Assert.IsFalse(cancelled);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void Cancel_BeforeThreshold_ClearsPointerState()
        {
            var c = new SelectionBoxController { Space = BoxSpace.Screen, DragThresholdPixels = 10f };
            bool cancelled = false;
            c.Cancelled += _ => cancelled = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false, id: 1));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: true, up: false, id: 1));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: false, up: false, present: false, id: 1));

            Assert.IsFalse(cancelled);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
            Assert.AreEqual(int.MinValue, c.ActivePointerId);

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false, id: 2));
            c.Feed(Pointer(new Vector2(50, 0), down: false, held: true, up: false, id: 2));
            Assert.IsTrue(c.IsDragging);
            Assert.AreEqual(2, c.ActivePointerId);
        }

        [Test]
        public void Drag_PastThreshold_ThenUp_Confirms()
        {
            var c = new SelectionBoxController { Space = BoxSpace.Screen, DragThresholdPixels = 4f };
            BoxRectData? confirmed = null;
            c.Confirmed += r => confirmed = r;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: false));
            Assert.IsTrue(c.IsDragging);

            c.Feed(Pointer(new Vector2(100, 0), down: false, held: false, up: true));
            Assert.IsTrue(confirmed.HasValue, "Confirmed event should fire");
            Assert.AreEqual(BoxState.Confirmed, c.Current.State);
        }

        [Test]
        public void Drag_WorldXZ_MapsScreenToWorldXZ()
        {
            var c = new SelectionBoxController
            {
                Space = BoxSpace.WorldXZ,
                DragThresholdPixels = 1f,
                ScreenToWorldPoint = s => new Vector2(s.x, s.y * 10f),
            };
            BoxRectData? confirmed = null;
            c.Confirmed += r => confirmed = r;

            c.Feed(Pointer(new Vector2(0, 1), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(1, 2), down: false, held: true, up: true));

            Assert.IsTrue(confirmed.HasValue);
            var rect = confirmed.Value;
            Assert.AreEqual(BoxSpace.WorldXZ, rect.Space);
            Assert.AreEqual(0f, rect.Rect.xMin);
            Assert.AreEqual(10f, rect.Rect.yMin);
            Assert.AreEqual(1f, rect.Rect.width);
            Assert.AreEqual(10f, rect.Rect.height);
        }

        [Test]
        public void WorldXZ_WithoutMapping_StaysHidden_NoConfirm()
        {
            var c = new SelectionBoxController { Space = BoxSpace.WorldXZ, DragThresholdPixels = 1f };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void WorldXZ_MappingReturnsNull_StaysHidden_NoConfirm()
        {
            var c = new SelectionBoxController
            {
                Space = BoxSpace.WorldXZ,
                DragThresholdPixels = 1f,
                ScreenToWorldPoint = _ => null,
            };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }

        [Test]
        public void SmallDrag_BelowThreshold_Up_Hides_NoConfirm()
        {
            var c = new SelectionBoxController { Space = BoxSpace.Screen, DragThresholdPixels = 100f };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: true, up: false));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: false, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(BoxState.Hidden, c.Current.State);
        }
    }
}

