# MUD.Modules.SelectionBox.Renderer.RendererFeature

URP `ScriptableRendererFeature` backend. `RendererFeatureSelectionBoxRenderer` feeds snapshots to `SelectionBoxRendererFeature`, which draws each box with a single-pass quad in one command buffer.

![Demo](Documentation~/screenshot.png)

## Setup

1. Add `SelectionBoxRendererFeature` to your URP renderer asset.
2. Add `RendererFeatureSelectionBoxRenderer` next to your driver and set `targetCamera`.
3. Optionally set `screenDistance` on the feature for `Screen` rects.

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
| `AnimatedDash` | Yes | CPU-advanced via `SelectionBoxRenderMath.AdvanceDash` (`DeltaTime`, `UnscaledDeltaTime`, `Manual`; negative speed reverses). Phase comes from a shared clock, so all boxes animate in sync. |
| `Layering` | Partial | `WorldXZ`: independent Fill/Outline ZOffset (two draws when they differ). Sorting layer/order do not apply inside a single URP pass. `Screen`: ZOffset does not apply. |

## Notes and limits

- Only the configured `targetCamera` draws; a null `targetCamera` draws on every camera.
- `SelectionBoxMaterial.Resolve` converts style values to rect units; dash phase is passed per draw in a `MaterialPropertyBlock`.
- The feature creates its own hidden material from `settings.material`, the shader package's `Resources/SelectionBoxRect` fallback, or `Shader.Find("MUD/SelectionBox/Rect")`. It does not modify the material asset.
- Visibility: `Apply` sets visibility from `snapshot.IsVisible`. `SetVisible(false)` hides until the next `Apply`; `SetVisible(true)` cannot show a hidden snapshot.

## Sample

`RenderRendererFeatureDemo` toggles spaces, fill/stroke, line modes, corner radius, stroke offset, orders and dash animation on an orthographic camera. Apply `SelectionBoxRendererFeature` to the renderer asset used by the scene camera.
