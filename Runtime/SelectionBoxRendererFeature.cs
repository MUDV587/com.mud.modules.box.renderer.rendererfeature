using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MUD.Modules.Box.Renderer.RendererFeature
{
    public interface IBoxRendererFeatureProvider
    {
        bool IsVisible { get; }
        BoxSnapshot Snapshot { get; }
        Camera TargetCamera { get; }
        float WorldY { get; }
        /// <summary>Animated dash phase in StrokeSpace units, advanced on the CPU by the provider.</summary>
        float AnimOffset { get; }
    }

    /// <summary>URP renderer feature drawing selection rects in one command buffer. Single-pass shader, one draw per box.</summary>
    public sealed class SelectionBoxRendererFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;
            [Tooltip("Optional material. Only its shader is used; properties are set per draw.")]
            public Material material;
            [Tooltip("Distance in front of the camera for Screen rects.")]
            public float screenDistance = 10f;
        }

        public Settings settings = new Settings();
        private SelectionBoxURPPass _pass;
        private static readonly List<IBoxRendererFeatureProvider> Providers = new List<IBoxRendererFeatureProvider>(4);

        public static void Register(IBoxRendererFeatureProvider provider)
        {
            if (!IsAlive(provider)) return;
            Providers.RemoveAll(p => !IsAlive(p));
            if (!Providers.Contains(provider)) Providers.Add(provider);
        }

        public static void Unregister(IBoxRendererFeatureProvider provider)
        {
            if (provider != null) Providers.Remove(provider);
        }

        // Providers are UnityEngine.Object components; the interface's == does not use Unity's
        // destroyed-object overload, so a destroyed provider must be detected explicitly
        // (e.g. when domain reload is disabled and the static list survives a play session).
        private static bool IsAlive(IBoxRendererFeatureProvider provider)
            => provider != null && (!(provider is Object unityObject) || unityObject != null);

        public override void Create()
        {
            _pass?.Dispose();
            _pass = new SelectionBoxURPPass(settings) { renderPassEvent = settings.passEvent };
            _pass.Initialize();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_pass == null) return;
            Providers.RemoveAll(p => !IsAlive(p));
            if (Providers.Count == 0) return;
            _pass.renderPassEvent = settings.passEvent;
            _pass.Setup(Providers);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _pass?.Dispose();
        }

        private sealed class SelectionBoxURPPass : ScriptableRenderPass
        {
            private readonly Settings _settings;
            private readonly List<IBoxRendererFeatureProvider> _providers = new List<IBoxRendererFeatureProvider>(4);
            private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
            private Mesh _mesh;
            private Material _material;
            private Shader _fallbackShader;
            private CommandBuffer _cmd;

            public SelectionBoxURPPass(Settings settings) => _settings = settings;

            public void Initialize()
            {
                _mesh = new Mesh { name = "SelectionBoxURP", hideFlags = HideFlags.HideAndDontSave };
                _mesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0) });
                _mesh.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                _mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                _mesh.RecalculateBounds();

                var shader = _settings.material != null ? _settings.material.shader : null;
                if (shader == null)
                {
                    var fallback = Resources.Load<Material>("SelectionBoxRect");
                    shader = fallback != null ? fallback.shader : Shader.Find(BoxMaterial.ShaderName);
                }
                _fallbackShader = shader;
                EnsureMaterial();
                _cmd = new CommandBuffer { name = "SelectionBoxURP" };
            }

            /// <summary>Recreates the material when the settings' material or shader changes at runtime.</summary>
            private void EnsureMaterial()
            {
                var shader = _settings.material != null ? _settings.material.shader : _fallbackShader;
                if (shader == null)
                {
                    if (_material != null) Object.DestroyImmediate(_material);
                    _material = null;
                    return;
                }
                if (_material != null && _material.shader == shader) return;
                if (_material != null) Object.DestroyImmediate(_material);
                _material = new Material(shader) { name = "SelectionBoxURP", hideFlags = HideFlags.HideAndDontSave };
            }

            public void Setup(List<IBoxRendererFeatureProvider> providers)
            {
                _providers.Clear();
                _providers.AddRange(providers);
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (_providers.Count == 0 || _mesh == null) return;
                EnsureMaterial();
                if (_material == null) return;
                var cam = renderingData.cameraData.camera;
                if (cam == null) return;
                _cmd.Clear();

                for (int i = 0; i < _providers.Count; i++)
                {
                    var p = _providers[i];
                    if (!IsAlive(p) || !p.IsVisible) continue;
                    var snap = p.Snapshot;
                    if (!snap.IsVisible) continue;
                    if (p.TargetCamera != null && p.TargetCamera != cam) continue;
                    DrawSnapshot(_cmd, cam, snap, p.WorldY, p.AnimOffset);
                }

                context.ExecuteCommandBuffer(_cmd);
            }

            private void DrawSnapshot(CommandBuffer cmd, Camera cam, BoxSnapshot snap, float worldY, float animOffset)
            {
                var rect = snap.Rect.Rect;
                float w = Mathf.Max(BoxRenderMath.MinSize, rect.width);
                float h = Mathf.Max(BoxRenderMath.MinSize, rect.height);
                bool xz = snap.Rect.Space == BoxSpace.WorldXZ;

                if (xz)
                {
                    Vector3 center = new Vector3(rect.center.x, worldY, rect.center.y);
                    Quaternion rot = Quaternion.Euler(90f, 0f, 0f);
                    float ppu = BoxRenderMath.PixelsPerUnitOnXZ(cam, center);
                    var resolved = BoxMaterial.Resolve(snap.Style, new Vector2(w, h), ppu, animOffset, false);
                    float fillZ = worldY + snap.Layering.Fill.ZOffset;
                    float outlineZ = worldY + snap.Layering.Outline.ZOffset;

                    if (Mathf.Abs(fillZ - outlineZ) > 1e-6f)
                    {
                        // Separate layers: fill at Fill.ZOffset, stroke at Outline.ZOffset.
                        Draw(cmd, new Vector3(rect.center.x, fillZ, rect.center.y), rot, new Vector3(w, h, 1f), resolved, 0f);
                        Draw(cmd, new Vector3(rect.center.x, outlineZ, rect.center.y), rot, new Vector3(w, h, 1f), resolved, 1f);
                    }
                    else
                    {
                        Draw(cmd, new Vector3(rect.center.x, outlineZ, rect.center.y), rot, new Vector3(w, h, 1f), resolved, 2f);
                    }
                    return;
                }

                float dist = Mathf.Max(0.01f, _settings.screenDistance);
                var quad = BoxQuad.FromScreenRect(cam, rect, dist);
                var rotation = quad.FacingRotation(cam);
                float screenPpu = BoxRenderMath.PixelsPerUnitFacingCamera(cam, quad.Center, dist);
                var screenResolved = BoxMaterial.Resolve(snap.Style, new Vector2(quad.Width, quad.Height), screenPpu, animOffset, true);
                Draw(cmd, quad.Center, rotation, new Vector3(quad.Width, quad.Height, 1f), screenResolved, 2f);
            }

            private void Draw(CommandBuffer cmd, Vector3 position, Quaternion rotation, Vector3 scale,
                in BoxMaterial.Resolved resolved, float mode)
            {
                _mpb.Clear();
                BoxMaterial.Apply(_mpb, resolved, mode);
                cmd.DrawMesh(_mesh, Matrix4x4.TRS(position, rotation, scale), _material, 0, 0, _mpb);
            }

            public void Dispose()
            {
                if (_mesh != null) Object.DestroyImmediate(_mesh);
                if (_material != null) Object.DestroyImmediate(_material);
                _cmd?.Dispose();
                _cmd = null;
            }
        }
    }
}
