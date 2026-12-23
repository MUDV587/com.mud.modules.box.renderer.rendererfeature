using NUnit.Framework;
using UnityEngine;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Renderer.RendererFeature.Tests
{
    public sealed class RendererFeatureSelectionBoxRendererTests
    {
        private static readonly SelectionBoxFeature[] Supported =
        {
            SelectionBoxFeature.Screen, SelectionBoxFeature.WorldXZ,
            SelectionBoxFeature.Fill, SelectionBoxFeature.Stroke,
            SelectionBoxFeature.CornerRadius, SelectionBoxFeature.DashedStroke,
            SelectionBoxFeature.AnimatedDash, SelectionBoxFeature.ScreenPixelStroke,
            SelectionBoxFeature.WorldUnitStroke, SelectionBoxFeature.Layering,
            SelectionBoxFeature.StrokeOffset, SelectionBoxFeature.DashShape,
        };

        [Test]
        public void IsSupported_And_Reports_URP_Feature_Set()
        {
            var go = new GameObject("RendererFeatureSelectionBoxRenderer");
            var r = go.AddComponent<RendererFeatureSelectionBoxRenderer>();
            try
            {
                Assert.IsTrue(r.IsSupported);
                foreach (SelectionBoxFeature f in System.Enum.GetValues(typeof(SelectionBoxFeature)))
                {
                    if (f == SelectionBoxFeature.None) continue;
                    bool want = System.Array.IndexOf(Supported, f) >= 0;
                    Assert.AreEqual(want, r.Supports(f), f.ToString());
                }

                Assert.IsTrue(r.Supports(SelectionBoxFeature.Screen | SelectionBoxFeature.WorldXZ | SelectionBoxFeature.Fill | SelectionBoxFeature.Stroke));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Visibility_Follows_Snapshot_And_SetVisible_Gate()
        {
            var go = new GameObject("RendererFeatureSelectionBoxRenderer");
            var r = go.AddComponent<RendererFeatureSelectionBoxRenderer>();
            try
            {
                var style = SelectionBoxStyle.DefaultScreen;
                var visible = new SelectionBoxSnapshot
                {
                    Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.Screen, Rect = new Rect(0f, 0f, 10f, 10f) },
                    Style = style,
                    Layering = SelectionBoxLayering.Default,
                };
                var hidden = SelectionBoxSnapshot.Hidden;

                Assert.IsFalse(r.IsVisible);
                r.Apply(visible);
                Assert.IsTrue(r.IsVisible);
                r.SetVisible(false);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsTrue(r.IsVisible);
                r.Apply(hidden);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsFalse(r.IsVisible);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Dispose_DoesNotDestroyHost_And_UnregistersProvider()
        {
            var field = typeof(SelectionBoxRendererFeature).GetField("Providers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var providers = (System.Collections.IList)field.GetValue(null);
            var go = new GameObject("RendererFeatureSelectionBoxRendererDisposeTest");
            var r = go.AddComponent<RendererFeatureSelectionBoxRenderer>();
            try
            {
                typeof(RendererFeatureSelectionBoxRenderer)
                    .GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(r, null);
                r.Apply(new SelectionBoxSnapshot
                {
                    Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.Screen, Rect = new Rect(0f, 0f, 10f, 10f) },
                    Style = SelectionBoxStyle.DefaultScreen,
                    Layering = SelectionBoxLayering.Default,
                });
                Assert.IsTrue(r.IsVisible);
                Assert.IsTrue(providers.Contains(r));

                r.Dispose();

                Assert.IsTrue(go != null, "Dispose must not destroy the host GameObject");
                Assert.IsFalse(r.IsVisible);
                Assert.IsFalse(providers.Contains(r));
            }
            finally
            {
                if (providers.Contains(r)) providers.Remove(r);
                Object.DestroyImmediate(go);
            }
        }
    }
}
