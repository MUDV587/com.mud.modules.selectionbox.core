# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-25

### Added

- `Samples~` mirrors for the eight Selection Demo scenes (ALINE, LineRenderer, RendererFeature, Shader, Shapes, SpriteRenderer, UGUI, UIToolkit) with READMEs, deterministic initial state and acceptance steps.
- Additive gesture flag (`Shift`/`Ctrl` at press), click event below the drag threshold, pixel snapping, viewport edge auto-scroll velocity (`EdgeScrollMargin`, `AutoScrollSpeed`, `AutoScrollVelocity`).
- README with usage examples and behavior notes.

### Fixed

- `SelectionBoxDriver.OnConfirmed` pushes `_controller.Current` instead of the event payload, so a `Confirmed` subscriber calling `Controller.Reset()` no longer leaves a stale box visible.
- `SelectionBoxController.Cancel` only cancels an in-progress drag, so a lost pointer or disabled driver no longer wipes a confirmed selection.
- `WorldXZ` selection start is anchored in world space once, so camera movement mid-drag does not shift the selection.
- `SelectionBoxDriver.OnDisable` cancels an in-flight drag and hides its renderer while keeping a confirmed selection.

## [0.1.0] - 2026-12-23

### Added

- Initial package: `SelectionBoxController` and `SelectionBoxDriver` for drag-to-select rects in Screen and WorldXZ space.
