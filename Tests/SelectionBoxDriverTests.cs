using System.Reflection;
using NUnit.Framework;
using UnityEngine;

using MUD.Modules.Box;
using MUD.Modules.Pointer;
namespace MUD.Modules.SelectionBox.Tests
{
    public sealed class SelectionBoxDriverTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private sealed class RecordingRenderer : MonoBehaviour, IBoxRenderer
        {
            public int ApplyCount;
            public BoxSnapshot Last;

            public bool IsSupported => true;
            public bool IsVisible { get; private set; }

            public void SetVisible(bool visible) { IsVisible = visible; }
            public void Apply(in BoxSnapshot snapshot) { ApplyCount++; Last = snapshot; }
            public bool Supports(BoxFeature feature) => false;
            public void Dispose() { }
        }

        [Test]
        public void OnEnable_Replays_Snapshot_To_AssignedRenderer()
        {
            var go = new GameObject("SelectionBoxDriverOnEnableTest");
            var rendererGo = new GameObject("SelectionBoxDriverOnEnableTestRenderer");
            try
            {
                var driver = go.AddComponent<SelectionBoxDriver>();
                var renderer = rendererGo.AddComponent<RecordingRenderer>();
                var t = typeof(SelectionBoxDriver);
                t.GetField("rendererBehaviour", PrivateInstance).SetValue(driver, renderer);
                Assert.AreEqual(0, renderer.ApplyCount);

                t.GetMethod("Awake", PrivateInstance).Invoke(driver, null);
                t.GetMethod("OnEnable", PrivateInstance).Invoke(driver, null);

                Assert.AreEqual(1, renderer.ApplyCount);
                Assert.AreEqual(BoxSnapshot.Hidden.IsVisible, renderer.Last.IsVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void OnDisable_Hides_AssignedRenderer()
        {
            var go = new GameObject("SelectionBoxDriverOnDisableTest");
            var rendererGo = new GameObject("SelectionBoxDriverOnDisableTestRenderer");
            try
            {
                var driver = go.AddComponent<SelectionBoxDriver>();
                var renderer = rendererGo.AddComponent<RecordingRenderer>();
                var t = typeof(SelectionBoxDriver);
                t.GetField("rendererBehaviour", PrivateInstance).SetValue(driver, renderer);
                t.GetMethod("Awake", PrivateInstance).Invoke(driver, null);
                t.GetMethod("OnEnable", PrivateInstance).Invoke(driver, null);
                renderer.SetVisible(true);

                t.GetMethod("OnDisable", PrivateInstance).Invoke(driver, null);

                Assert.IsFalse(renderer.IsVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void OnDisable_While_Pressing_Keeps_Resting_Confirmed_Box()
        {
            var go = new GameObject("SelectionBoxDriverRestingTest");
            try
            {
                var driver = go.AddComponent<SelectionBoxDriver>();
                var t = typeof(SelectionBoxDriver);
                t.GetMethod("Awake", PrivateInstance).Invoke(driver, null);
                t.GetMethod("OnEnable", PrivateInstance).Invoke(driver, null);

                var c = driver.Controller;
                c.Feed(new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = new Vector2(0f, 0f) });
                c.Feed(new PointerSnapshot { IsPresent = true, IsHeld = true, PointerId = 1, ScreenPosition = new Vector2(50f, 50f) });
                c.Feed(new PointerSnapshot { IsPresent = true, IsUp = true, PointerId = 1, ScreenPosition = new Vector2(50f, 50f) });
                Assert.AreEqual(BoxState.Confirmed, c.Current.State);

                // A fresh press below the threshold, then the driver is disabled mid-press.
                c.Feed(new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = new Vector2(300f, 300f) });
                t.GetMethod("OnDisable", PrivateInstance).Invoke(driver, null);

                Assert.AreEqual(BoxState.Confirmed, c.Current.State);
                Assert.AreEqual(int.MinValue, c.ActivePointerId);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Confirmed_Subscriber_Reset_Keeps_Renderer_Hidden_Regardless_Of_Subscription_Order()
        {
            var go = new GameObject("SelectionBoxDriverConfirmedResetTest");
            var rendererGo = new GameObject("SelectionBoxDriverConfirmedResetTestRenderer");
            var driver = go.AddComponent<SelectionBoxDriver>();
            var renderer = rendererGo.AddComponent<RecordingRenderer>();
            try
            {
                driver.SetRenderer(renderer);
                var t = typeof(SelectionBoxDriver);
                // Subscribe the resetting listener BEFORE the driver's OnEnable so the demo-style
                // handler runs before the driver's own Confirmed handler.
                driver.Controller.Confirmed += _ => driver.Controller.Reset();
                t.GetMethod("OnEnable", PrivateInstance).Invoke(driver, null);

                var c = driver.Controller;
                c.Feed(new PointerSnapshot { IsPresent = true, IsDown = true, PointerId = 1, ScreenPosition = new Vector2(10f, 10f) });
                c.Feed(new PointerSnapshot { IsPresent = true, IsHeld = true, PointerId = 1, ScreenPosition = new Vector2(80f, 90f) });
                c.Feed(new PointerSnapshot { IsPresent = true, IsUp = true, PointerId = 1, ScreenPosition = new Vector2(80f, 90f) });

                Assert.AreEqual(BoxState.Hidden, c.Current.State);
                Assert.IsFalse(renderer.Last.IsVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void SetRenderer_Replays_CurrentSnapshot()
        {
            var go = new GameObject("SelectionBoxDriverSetRendererTest");
            var rendererGo = new GameObject("SelectionBoxDriverSetRendererTestRenderer");
            var driver = go.AddComponent<SelectionBoxDriver>();
            var renderer = rendererGo.AddComponent<RecordingRenderer>();
            try
            {
                driver.SetRenderer(renderer);

                Assert.AreEqual(1, renderer.ApplyCount);
                Assert.AreEqual(BoxSnapshot.Hidden.IsVisible, renderer.Last.IsVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rendererGo);
            }
        }
    }
}
