using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

using MUD.Modules.Box;
using MUD.Modules.Pointer;
namespace MUD.Modules.SelectionBox.Tests.PlayMode
{
    public sealed class SelectionBoxDriverPlayModeTests
    {
        private sealed class ScriptedInput : MonoBehaviour, IPointerSource
        {
            public PointerSnapshot Pointer;
            public bool HasPointer;

            public bool TryGetPointer(out PointerSnapshot pointer)
            {
                pointer = Pointer;
                return HasPointer;
            }
        }

        private sealed class RecordingRenderer : MonoBehaviour, IBoxRenderer
        {
            public BoxSnapshot Last;
            public int ApplyCount;
            public bool IsSupported => true;
            public bool IsVisible { get; private set; }

            public void SetVisible(bool visible) => IsVisible = visible;

            public void Apply(in BoxSnapshot snapshot)
            {
                Last = snapshot;
                ApplyCount++;
                IsVisible = snapshot.IsVisible;
            }

            public bool Supports(BoxFeature feature) => false;
            public void Dispose() { }
        }

        private GameObject _driverGo;
        private GameObject _inputGo;
        private GameObject _rendererGo;

        [SetUp]
        public void SetUp()
        {
            _driverGo = new GameObject("driver");
            _inputGo = new GameObject("input");
            _rendererGo = new GameObject("renderer");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_driverGo);
            Object.Destroy(_inputGo);
            Object.Destroy(_rendererGo);
        }

        private (SelectionBoxDriver driver, ScriptedInput input, RecordingRenderer renderer) Wire()
        {
            var driver = _driverGo.AddComponent<SelectionBoxDriver>();
            var input = _inputGo.AddComponent<ScriptedInput>();
            var renderer = _rendererGo.AddComponent<RecordingRenderer>();
            driver.SetInputSource(input);
            driver.SetRenderer(renderer);
            return (driver, input, renderer);
        }

        [UnityTest]
        public IEnumerator Drag_Produces_Dragging_Then_Confirmed_Snapshot()
        {
            var (_, input, renderer) = Wire();
            yield return null;

            input.HasPointer = true;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsDown = true, ScreenPosition = new Vector2(10f, 10f), PointerId = 1 };
            yield return null;

            input.Pointer = new PointerSnapshot { IsPresent = true, IsHeld = true, ScreenPosition = new Vector2(110f, 90f), PointerId = 1 };
            yield return null;

            Assert.IsTrue(renderer.IsVisible, "dragging snapshot should be visible");
            Assert.AreEqual(BoxState.Dragging, renderer.Last.Rect.State);
            Assert.AreEqual(new Rect(10f, 10f, 100f, 80f), renderer.Last.Rect.Rect);

            input.Pointer = new PointerSnapshot { IsPresent = true, IsUp = true, ScreenPosition = new Vector2(110f, 90f), PointerId = 1 };
            yield return null;

            Assert.IsTrue(renderer.IsVisible, "confirmed snapshot stays visible");
            Assert.AreEqual(BoxState.Confirmed, renderer.Last.Rect.State);
            Assert.AreEqual(new Rect(10f, 10f, 100f, 80f), renderer.Last.Rect.Rect);
        }

        [UnityTest]
        public IEnumerator Small_Drag_Stays_Hidden()
        {
            var (_, input, renderer) = Wire();
            yield return null;

            input.HasPointer = true;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsDown = true, ScreenPosition = new Vector2(10f, 10f), PointerId = 1 };
            yield return null;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsUp = true, ScreenPosition = new Vector2(11f, 11f), PointerId = 1 };
            yield return null;

            Assert.IsFalse(renderer.IsVisible, "a click below the drag threshold must not show the box");
            Assert.AreEqual(BoxState.Hidden, renderer.Last.Rect.State);
        }

        [UnityTest]
        public IEnumerator Cancel_Hides_Snapshot()
        {
            var (_, input, renderer) = Wire();
            yield return null;

            input.HasPointer = true;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsDown = true, ScreenPosition = new Vector2(10f, 10f), PointerId = 1 };
            yield return null;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsHeld = true, ScreenPosition = new Vector2(110f, 90f), PointerId = 1 };
            yield return null;
            Assert.IsTrue(renderer.IsVisible);

            input.Pointer = new PointerSnapshot { IsPresent = true, IsHeld = true, CancelRequested = true, ScreenPosition = new Vector2(110f, 90f), PointerId = 1 };
            yield return null;

            Assert.IsFalse(renderer.IsVisible, "cancel must hide the box");
        }

        [UnityTest]
        public IEnumerator WorldSpace_Drag_Produces_WorldXZ_Rect()
        {
            var (driver, input, renderer) = Wire();
            yield return null;
            driver.Controller.Space = BoxSpace.WorldXZ;
            driver.Controller.ScreenToWorldPoint = screen => screen * 0.1f;

            input.HasPointer = true;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsDown = true, ScreenPosition = new Vector2(100f, 100f), PointerId = 1 };
            yield return null;
            input.Pointer = new PointerSnapshot { IsPresent = true, IsHeld = true, ScreenPosition = new Vector2(200f, 150f), PointerId = 1 };
            yield return null;

            Assert.AreEqual(BoxSpace.WorldXZ, renderer.Last.Rect.Space);
            Assert.AreEqual(new Rect(10f, 10f, 10f, 5f), renderer.Last.Rect.Rect);
        }

        [UnityTest]
        public IEnumerator Layering_And_Style_Reach_Renderer()
        {
            var (driver, _, renderer) = Wire();
            yield return null;

            var layering = BoxLayering.SplitByOrder(0, 3, 7, 0.1f, 0.2f);
            driver.SetLayering(layering);
            var style = BoxStyle.DefaultScreen;
            style.StrokeWidth = 7f;
            driver.ApplyStyle(style);
            yield return null;

            Assert.AreEqual(3, renderer.Last.Layering.Fill.SortingOrder);
            Assert.AreEqual(7, renderer.Last.Layering.Outline.SortingOrder);
            Assert.AreEqual(7f, renderer.Last.Style.StrokeWidth, 1e-4f);
        }
    }
}
