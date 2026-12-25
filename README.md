# MUD.Modules.Box.Renderer.RendererFeature

URP `ScriptableRendererFeature` backend for `IBoxRenderer` / `BoxSnapshot`. `RendererFeatureSelectionBoxRenderer` feeds snapshots to `SelectionBoxRendererFeature`, which draws each box with a single-pass quad in one command buffer.

![RendererFeature Renderer Demo](Documentation~/screenshot.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- Universal Render Pipeline (`com.unity.render-pipelines.universal` 14.0.0 or newer).
- [`com.mud.modules.box.core`](https://github.com/MUDV587/com.mud.modules.box.core) 0.2.0
- [`com.mud.modules.box.renderer.shader`](https://github.com/MUDV587/com.mud.modules.box.renderer.shader) 0.1.1 (shared `MUD/SelectionBox/Rect` shader)

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.box.renderer.rendererfeature.git#v0.1.1
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.box.renderer.rendererfeature": "https://github.com/MUDV587/com.mud.modules.box.renderer.rendererfeature.git#v0.1.1"
```

## Setup

1. Add `SelectionBoxRendererFeature` to your URP renderer asset (**Add Renderer Feature > Selection Box Renderer Feature**).
2. Add `RendererFeatureSelectionBoxRenderer` next to your driver and assign `targetCamera` (and `worldY` if needed).
3. Optionally set `screenDistance` on the feature for `Screen` rects.

```csharp
using MUD.Modules.Box.Renderer.RendererFeature;
using MUD.Modules.SelectionBox;

var renderer = gameObject.AddComponent<RendererFeatureSelectionBoxRenderer>();
driver.SetRenderer(renderer); // SelectionBoxDriver from com.mud.modules.selectionbox.core
```

## Supported features

| Feature | Supported | Notes |
|---|---|---|
| `Screen` | Yes | Projected to a camera-facing quad at `screenDistance`; exact for orthographic, perspective and rotated cameras. |
| `WorldXZ` | Yes | Drawn flat on the XZ plane at `worldY`; `Fill.ZOffset` and `Outline.ZOffset` shift fill and stroke independently. |
| `Fill` | Yes | Full rect. |
| `Stroke` | Yes | Inside stroke composited in the shader. |
| `ScreenPixelStroke` / `WorldUnitStroke` | Yes | Converted with pixels-per-unit at the rect center. |
| `CornerRadius` | Yes | Rounded corners for fill and stroke. |
| `DashedStroke` (`Dashed`, `Custom`) | Yes | Dash/gap follow `StrokeSpace` and `DashScale`. |
| `Dotted` | Yes | Dash length = stroke width, gap = 1.5 × stroke width. |
| `DashShape` | Yes | `Basic` and `Rounded`. |
| `StrokeOffset` | Yes | Fill edge offset from the stroke's inner edge. |
| `AnimatedDash` | Yes | CPU-advanced via `BoxRenderMath.AdvanceDash` (`DeltaTime`, `UnscaledDeltaTime`, `Manual`; negative speed reverses). Phase comes from a shared clock, so all boxes animate in sync. |
| `Layering` | Partial | `WorldXZ`: independent Fill/Outline ZOffset (two draws when they differ). Sorting layer/order do not apply inside a single URP pass. `Screen`: ZOffset does not apply. |

## Notes and limits

- Only the configured `targetCamera` draws; a null `targetCamera` draws on every camera.
- `IsSupported` always returns `true`: the backend has no per-component references to validate. The `SelectionBoxRendererFeature` must be added to the URP renderer asset used by the camera, otherwise nothing is drawn (there is no reliable runtime check for that).
- `BoxMaterial.Resolve` converts style values to rect units; dash phase is passed per draw in a `MaterialPropertyBlock`.
- The feature creates its own hidden material from `settings.material`, the shader package's `Resources/SelectionBoxRect` fallback, or `Shader.Find("MUD/SelectionBox/Rect")`. It does not modify the material asset.
- Visibility: `Apply` sets visibility from `snapshot.IsVisible`. `SetVisible(false)` hides until the next `Apply`; `SetVisible(true)` cannot show a hidden snapshot.
- Registering providers is static (`SelectionBoxRendererFeature.Providers`); destroyed providers are pruned automatically.

## Sample

`RenderRendererFeatureDemo` (in `Samples~/RenderRendererFeatureDemo`) is a renderer-only demo: hidden by default, left-drag creates up to eight recycled boxes, and the panel toggles `Space`, fill/stroke, colors, line modes, dash controls, caps, corner radius, stroke offset, orders and dash animation. Apply `SelectionBoxRendererFeature` to the renderer asset used by the scene camera.

## License

MIT. See [LICENSE](./LICENSE).
