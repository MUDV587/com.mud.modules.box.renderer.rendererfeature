using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Renderer.RendererFeature.Tests
{
    public sealed class SelectionBoxRendererFeaturePixelTests
    {
        [Test]
        public void WorldXZ_SinglePass_Golden_Pixels()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                Assert.Ignore("URP render pipeline required");
            if (Shader.Find("MUD/SelectionBox/Rect") == null)
                Assert.Ignore("MUD/SelectionBox/Rect shader required");

            var camGO = new GameObject("PixelTestCam");
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 10f, 0f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.cullingMask = ~0;

            var go = new GameObject("PixelTestBox");
            var r = go.AddComponent<RendererFeatureSelectionBoxRenderer>();
            r.ConfigureWorld(cam, 0f);
            var style = SelectionBoxStyle.DefaultWorld; style.StrokeWidth = 0.1f;
            r.Apply(new SelectionBoxSnapshot
            {
                Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.WorldXZ, Rect = new Rect(-1f, -1f, 2f, 2f), PointerId = -1 },
                Style = style, Layering = SelectionBoxLayering.Default,
            });
            SelectionBoxRendererFeature.Register(r); // P5 pixel test; not asserting OnEnable timing here

            RenderTexture rt = null; Texture2D tex = null; var prev = RenderTexture.active;
            int nonzero = 0; Color center = default, outside = default;
            try
            {
                const int W = 64, H = 64;
                rt = new RenderTexture(W, H, 24); tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = prev; cam.targetTexture = null;
                foreach (var p in tex.GetPixels()) if (p.a > 0.01f) nonzero++;
                center = tex.GetPixel(W / 2, H / 2); outside = tex.GetPixel(W - 1, H - 1);
            }
            finally
            {
                RenderTexture.active = prev;
                SelectionBoxRendererFeature.Unregister(r);
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                Object.DestroyImmediate(go); Object.DestroyImmediate(camGO);
            }

            Assert.Greater(nonzero, 0, "selection box should render pixels");
            Assert.Greater(center.a, 0.001f, "center should be filled");
            Assert.Less(outside.a, 0.001f, "corner outside box should be transparent");
        }

        private static float SdRoundRect(float x, float y, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(x) - halfW + r;
            float qy = Mathf.Abs(y) - halfH + r;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float PerimeterPos(float x, float y, float halfW, float halfH, float r)
        {
            float w = halfW * 2f;
            float h = halfH * 2f;
            float lx = x + halfW;
            float ly = y + halfH;
            float sx = w - 2f * r;
            float sy = h - 2f * r;
            const float halfPi = Mathf.PI * 0.5f;
            float arc = r * halfPi;

            if (lx <= r && ly <= r)
            {
                float a = Mathf.Atan2(ly - r, lx - r);
                if (a < 0f) a += Mathf.PI * 2f;
                float t = Mathf.Clamp(a - Mathf.PI, 0f, halfPi);
                return 2f * sx + 2f * sy + 3f * arc + t * r;
            }
            if (lx >= w - r && ly <= r)
            {
                float t = Mathf.Clamp(Mathf.Atan2(ly - r, lx - (w - r)) + halfPi, 0f, halfPi);
                return sx + t * r;
            }
            if (lx >= w - r && ly >= h - r)
            {
                float t = Mathf.Clamp(Mathf.Atan2(ly - (h - r), lx - (w - r)), 0f, halfPi);
                return sx + arc + sy + t * r;
            }
            if (lx <= r && ly >= h - r)
            {
                float t = Mathf.Clamp(Mathf.Atan2(ly - (h - r), lx - r) - halfPi, 0f, halfPi);
                return 2f * sx + sy + 2f * arc + t * r;
            }
            if (ly <= r) return lx - r;
            if (lx >= w - r) return sx + arc + (ly - r);
            if (ly >= h - r) return sx + sy + 2f * arc + (w - r - lx);
            return 2f * sx + sy + 3f * arc + (h - r - ly);
        }

        [Test]
        public void WorldXZ_Rounded_Dashed_Perimeter_Matches_ArcLength()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                Assert.Ignore("URP render pipeline required");
            if (Shader.Find("MUD/SelectionBox/Rect") == null)
                Assert.Ignore("MUD/SelectionBox/Rect shader required");

            var camGO = new GameObject("PixelTestRoundedDashCam");
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 4f;
            cam.transform.position = new Vector3(0f, 10f, 0f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.cullingMask = ~0;

            var go = new GameObject("PixelTestRoundedDashBox");
            var r = go.AddComponent<RendererFeatureSelectionBoxRenderer>();
            r.ConfigureWorld(cam, 0f);
            var style = SelectionBoxStyle.DefaultWorld;
            style.FillEnabled = false;
            style.StrokeEnabled = true;
            style.StrokeColor = Color.white;
            style.OpacityMultiplier = 1f;
            style.StrokeSpace = StrokeSpace.WorldUnits;
            style.StrokeWidth = 0.25f;
            style.CornerRadius = 1f;
            style.LineMode = SelectionBoxLineMode.Dashed;
            style.DashLength = 0.8f;
            style.GapLength = 0.4f;
            style.DashScale = 1f;
            style.DashOffset = 0f;
            style.DashShape = DashShape.Basic;
            r.Apply(new SelectionBoxSnapshot
            {
                Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.WorldXZ, Rect = new Rect(-2f, -2f, 4f, 4f), PointerId = -1 },
                Style = style, Layering = SelectionBoxLayering.Default,
            });
            SelectionBoxRendererFeature.Register(r);

            RenderTexture rt = null; Texture2D tex = null; var prev = RenderTexture.active;
            int tested = 0, cornerTested = 0, mismatches = 0;
            try
            {
                const int W = 128, H = 128;
                rt = new RenderTexture(W, H, 24); tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = prev; cam.targetTexture = null;

                const float half = 2f, radius = 1f, stroke = 0.25f, dash = 0.8f, gap = 0.4f, cycle = dash + gap;
                const float pxPerUnit = 16f;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float wx = (x + 0.5f) / pxPerUnit - 4f;
                        float wz = (y + 0.5f) / pxPerUnit - 4f;
                        float d = SdRoundRect(wx, wz, half, half, radius);
                        if (d > -0.04f || d < -stroke + 0.04f) continue;

                        float tt = Mathf.Repeat(PerimeterPos(wx, wz, half, half, radius), cycle);
                        const float margin = 0.05f;
                        if (tt < margin || tt > cycle - margin || Mathf.Abs(tt - dash) < margin) continue;

                        bool expectedOn = tt < dash;
                        bool actualOn = tex.GetPixel(x, y).a > 0.5f;
                        tested++;
                        if (Mathf.Abs(wx) >= half - radius && Mathf.Abs(wz) >= half - radius) cornerTested++;
                        if (actualOn != expectedOn) mismatches++;
                    }
                }
            }
            finally
            {
                RenderTexture.active = prev;
                SelectionBoxRendererFeature.Unregister(r);
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                Object.DestroyImmediate(go); Object.DestroyImmediate(camGO);
            }

            Assert.Greater(tested, 0, "rounded dashed stroke should produce sample pixels");
            Assert.Greater(cornerTested, 0, "rounded corners should be sampled");
            Assert.AreEqual(0, mismatches, "dash pixels should follow rounded-rect arc-length perimeter");
        }
    }
}

