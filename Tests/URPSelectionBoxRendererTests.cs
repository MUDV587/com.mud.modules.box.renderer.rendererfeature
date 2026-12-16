using NUnit.Framework;
using UnityEngine;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Render.URPFeature.Tests
{
    public sealed class URPSelectionBoxRendererTests
    {
        private static readonly SelectionBoxFeature[] Supported =
        {
            SelectionBoxFeature.Screen, SelectionBoxFeature.WorldXZ,
            SelectionBoxFeature.Fill, SelectionBoxFeature.Stroke,
            SelectionBoxFeature.CornerRadius, SelectionBoxFeature.DashedStroke,
            SelectionBoxFeature.AnimatedDash, SelectionBoxFeature.ScreenPixelStroke,
            SelectionBoxFeature.WorldUnitStroke, SelectionBoxFeature.Layering,
            SelectionBoxFeature.StrokeOffset,
        };

        [Test]
        public void IsSupported_And_Reports_URP_Feature_Set()
        {
            var go = new GameObject("URPSelectionBoxRenderer");
            var r = go.AddComponent<URPSelectionBoxRenderer>();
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
    }
}
