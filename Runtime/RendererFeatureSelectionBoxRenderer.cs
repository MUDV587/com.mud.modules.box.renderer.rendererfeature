using UnityEngine;

namespace MUD.Modules.SelectionBox.Renderer.RendererFeature
{
    /// <summary>Feeds a snapshot to <see cref="SelectionBoxRendererFeature"/>. Rendering happens in a URP pass; no GameObjects are spawned.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/URP Feature Selection Box Renderer")]
    public sealed class RendererFeatureSelectionBoxRenderer : MonoBehaviour, ISelectionBoxRenderer, ISelectionBoxRendererFeatureProvider, IWorldRectCapable, IScreenOverlayCapable, IStyleCapable, IDashAnimatedCapable, ISpriteLayeredCapable
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float worldY = 0f;

        private const SelectionBoxFeature Features =
            SelectionBoxFeature.Screen | SelectionBoxFeature.WorldXZ |
            SelectionBoxFeature.Fill | SelectionBoxFeature.Stroke |
            SelectionBoxFeature.CornerRadius | SelectionBoxFeature.DashedStroke |
            SelectionBoxFeature.AnimatedDash | SelectionBoxFeature.ScreenPixelStroke |
            SelectionBoxFeature.WorldUnitStroke | SelectionBoxFeature.Layering |
            SelectionBoxFeature.StrokeOffset | SelectionBoxFeature.DashShape;

        private SelectionBoxSnapshot _snapshot;
        private bool _visible;
        private float _animOffset;

        private bool IsCurrentlyVisible => _visible && _snapshot.IsVisible;

        // Always true: the URP renderer feature is optional. Without it in the renderer asset
        // nothing draws, and there is no reliable runtime check for that from here.
        public bool IsSupported => true;
        public bool IsVisible => IsCurrentlyVisible;
        public bool Supports(SelectionBoxFeature feature) => (Features & feature) == feature;

        public SelectionBoxSnapshot Snapshot => _snapshot;
        public Camera TargetCamera => targetCamera;
        public float WorldY => worldY;
        public float AnimOffset => _animOffset;

        private void OnEnable() => SelectionBoxRendererFeature.Register(this);
        private void OnDisable() => SelectionBoxRendererFeature.Unregister(this);

        private void Update()
        {
            if (!IsCurrentlyVisible) return;
            SelectionBoxRenderMath.AdvanceDash(ref _animOffset, _snapshot.Style);
        }

        public void ConfigureWorld(Camera worldCamera, float worldY = 0f) { targetCamera = worldCamera; this.worldY = worldY; }
        public void ConfigureScreenOverlay(Canvas canvas)
        {
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            { targetCamera = canvas.worldCamera; }
        }

        public void SetStyle(SelectionBoxStyle style) { _snapshot.Style = style; }
        public void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource)
        {
            var s = _snapshot.Style;
            s.DashAnimated = enabled; s.DashSpeed = speed;
            s.DashDirection = direction == 0f ? 1f : direction; s.DashTimeSource = timeSource;
            _snapshot.Style = s;
        }
        public void SetLayering(SelectionBoxLayering layering) => _snapshot.Layering = layering;
        public void SetVisible(bool visible) => _visible = visible;
        public void Apply(in SelectionBoxSnapshot snapshot) { _snapshot = snapshot; _visible = snapshot.IsVisible; }
        public void Dispose() { _visible = false; SelectionBoxRendererFeature.Unregister(this); }
    }
}
