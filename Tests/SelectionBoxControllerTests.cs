using NUnit.Framework;
using UnityEngine;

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
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
            Assert.IsFalse(c.IsDragging);
        }

        [Test]
        public void Reset_ReturnsToHidden()
        {
            var c = new SelectionBoxController { Space = SelectionBoxSpace.Screen, DragThresholdPixels = 1f };
            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(50, 0), down: false, held: true, up: false));
            c.Reset();
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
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
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
        }

        [Test]
        public void Drag_PastThreshold_ThenUp_Confirms()
        {
            var c = new SelectionBoxController { Space = SelectionBoxSpace.Screen, DragThresholdPixels = 4f };
            SelectionBoxRectData? confirmed = null;
            c.Confirmed += r => confirmed = r;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: false));
            Assert.IsTrue(c.IsDragging);

            c.Feed(Pointer(new Vector2(100, 0), down: false, held: false, up: true));
            Assert.IsTrue(confirmed.HasValue, "Confirmed event should fire");
            Assert.AreEqual(SelectionBoxState.Confirmed, c.Current.State);
        }

        [Test]
        public void Drag_WorldXZ_MapsScreenToWorldXZ()
        {
            var c = new SelectionBoxController
            {
                Space = SelectionBoxSpace.WorldXZ,
                DragThresholdPixels = 1f,
                ScreenToWorldPoint = s => new Vector2(s.x, s.y * 10f),
            };
            SelectionBoxRectData? confirmed = null;
            c.Confirmed += r => confirmed = r;

            c.Feed(Pointer(new Vector2(0, 1), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(1, 2), down: false, held: true, up: true));

            Assert.IsTrue(confirmed.HasValue);
            var rect = confirmed.Value;
            Assert.AreEqual(SelectionBoxSpace.WorldXZ, rect.Space);
            Assert.AreEqual(0f, rect.Rect.xMin);
            Assert.AreEqual(10f, rect.Rect.yMin);
            Assert.AreEqual(1f, rect.Rect.width);
            Assert.AreEqual(10f, rect.Rect.height);
        }

        [Test]
        public void WorldXZ_WithoutMapping_StaysHidden_NoConfirm()
        {
            var c = new SelectionBoxController { Space = SelectionBoxSpace.WorldXZ, DragThresholdPixels = 1f };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
        }

        [Test]
        public void WorldXZ_MappingReturnsNull_StaysHidden_NoConfirm()
        {
            var c = new SelectionBoxController
            {
                Space = SelectionBoxSpace.WorldXZ,
                DragThresholdPixels = 1f,
                ScreenToWorldPoint = _ => null,
            };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(100, 0), down: false, held: true, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
        }

        [Test]
        public void SmallDrag_BelowThreshold_Up_Hides_NoConfirm()
        {
            var c = new SelectionBoxController { Space = SelectionBoxSpace.Screen, DragThresholdPixels = 100f };
            bool confirmed = false;
            c.Confirmed += _ => confirmed = true;

            c.Feed(Pointer(new Vector2(0, 0), down: true, held: false, up: false));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: true, up: false));
            c.Feed(Pointer(new Vector2(1, 0), down: false, held: false, up: true));

            Assert.IsFalse(confirmed);
            Assert.AreEqual(SelectionBoxState.Hidden, c.Current.State);
        }
    }
}

