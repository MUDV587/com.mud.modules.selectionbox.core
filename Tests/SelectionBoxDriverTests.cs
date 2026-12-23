using System.Reflection;
using NUnit.Framework;
using UnityEngine;

using MUD.Modules.Box;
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
            public bool IsVisible => false;

            public void SetVisible(bool visible) { }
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
