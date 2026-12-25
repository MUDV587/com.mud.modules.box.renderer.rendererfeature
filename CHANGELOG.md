# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.1] - 2026-12-25

### Fixed

- Prunes destroyed providers from the static provider list.
- Releases the previous render pass when the feature is recreated and syncs `passEvent`.
- Null-checks providers in `AddRenderPasses` and destroys stale materials when the shader is missing.
- README documents that `IsSupported` is always `true` and the feature must be added to the URP renderer asset.
- Demo scripts track and display `Last: none / confirmed / cleared` in the stats bar; refreshed README and preview screenshot.

## [0.1.0] - 2026-12-23

### Added

- Initial package: `SelectionBoxRendererFeature` and `RendererFeatureSelectionBoxRenderer` single-pass quad renderer.
