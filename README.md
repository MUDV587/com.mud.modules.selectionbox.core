# MUD.Modules.SelectionBox.Core

Drag-to-select interaction for Unity: a plain C# controller plus a `MonoBehaviour` driver that wires a pointer source, the controller, and any `com.mud.modules.box.renderer.*` backend together.

![Selection Demo](Documentation~/screenshot.png)

*Selection Demo (ALINE): left-drag creates selection boxes (up to eight slots recycle round-robin), with Screen/WorldXZ space, style edits, Legacy ↔ Input System switching and a `Clear` reset.*

## Features

- **`SelectionBoxController`** - Plain C# controller driven by `IPointerSource` / `PointerSnapshot`:
  - Left-drag creates a rect after `DragThresholdPixels` (default 4 px); releases below the threshold raise `Clicked` instead.
  - `BoxSpace.Screen` (screen pixels) or `BoxSpace.WorldXZ` (world XZ plane; anchor the start point in world space through `ScreenToWorldPoint` so camera movement mid-drag does not drift the selection).
  - `Shift` or `Ctrl` held at press marks the gesture `Additive`; `SnapStep` snaps screen positions; `Viewport` + `EdgeScrollMargin` / `AutoScrollSpeed` expose `AutoScrollVelocity` for host-driven edge auto-scroll.
  - `Changed` / `Confirmed` / `Cancelled` / `Clicked` events; `Cancel()` aborts an in-flight drag and restores the hidden state; `Reset()` clears the current rect and pointer state.
  - Ignores secondary pointers while a primary pointer is active; a vanished pointer or `CancelRequested` cancels the drag.
- **`SelectionBoxDriver`** - Optional `MonoBehaviour` that ticks the controller from an `IPointerSource` and pushes snapshots to an `IBoxRenderer`:
  - `SetInputSource`, `SetRenderer`, `ApplyStyle`, `SetLayering`; configures `IWorldRectCapable` renderers with the world camera and `worldY`.
  - `Controller` and `CurrentSnapshot` expose the live controller and the last pushed snapshot.
  - On `Confirmed` the driver pushes the controller's current state (not the event payload), so a demo or listener calling `Controller.Reset()` inside the event does not resurrect a duplicate box.
- **Backend agnostic** - Works with all eight renderer backends (ALINE, LineRenderer, RendererFeature, Shader, Shapes, SpriteRenderer, UGUI, UIToolkit); `ISpriteLayeredCapable` receives layering updates.

## Requirements

- Unity **2022.3 LTS** or newer.
- [`com.mud.modules.box.core`](https://github.com/MUDV587/com.mud.modules.box.core) 0.2.0
- [`com.mud.modules.pointer.core`](https://github.com/MUDV587/com.mud.modules.pointer.core) 0.1.0

An input source is required at runtime, for example [`com.mud.modules.pointer.input.legacy`](https://github.com/MUDV587/com.mud.modules.pointer.input.legacy) (`LegacySelectionBoxInputSource`) or [`com.mud.modules.pointer.input.inputsystem`](https://github.com/MUDV587/com.mud.modules.pointer.input.inputsystem) (`InputSystemSelectionBoxInputSource`).

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.selectionbox.core.git#v0.2.0
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.selectionbox.core": "https://github.com/MUDV587/com.mud.modules.selectionbox.core.git#v0.2.0"
```

## Quick Start

### Driver + input source + renderer

```csharp
using MUD.Modules.Box;
using MUD.Modules.Pointer.Input.Legacy;
using MUD.Modules.SelectionBox;
using UnityEngine;

public sealed class SelectionExample : MonoBehaviour
{
    [SerializeField] private SelectionBoxDriver driver;
    [SerializeField] private MonoBehaviour rendererBehaviour; // any IBoxRenderer backend component

    private void OnEnable()
    {
        driver.SetInputSource(new LegacySelectionBoxInputSource());
        driver.SetRenderer((IBoxRenderer)rendererBehaviour);
        driver.ApplyStyle(BoxStyle.DefaultScreen);
        driver.Controller.Confirmed += rect => Debug.Log($"selected {rect.Rect}");
    }
}
```

### Controller only

```csharp
using MUD.Modules.Box;
using MUD.Modules.Pointer;
using UnityEngine;

var controller = new SelectionBoxController
{
    Space = BoxSpace.Screen,
    SnapStep = 0f,
    DragThresholdPixels = 4f,
};
controller.Changed += rect => { /* live preview */ };
controller.Confirmed += rect => { /* commit */ };
controller.Cancelled += rect => { /* rollback */ };
controller.Clicked += screenPos => { /* click without drag */ };

// each frame:
controller.Tick(pointerSource);
```

For `WorldXZ`, assign `controller.ScreenToWorldPoint = screen => BoxRenderMath.TryScreenToWorldXZ(camera, screen, worldY, out var xz) ? xz : null;` (the driver does this for you when `space = BoxSpace.WorldXZ` and `worldCamera` is assigned).

## Behavior notes

- **Drag threshold** - The rect stays hidden until the pointer moves at least `DragThresholdPixels` from the press position. Releasing earlier raises `Clicked` with the press position and leaves no rect.
- **Confirmed state** - After release the controller keeps `Current` as a `Confirmed` rect until `Reset()` is called. `Cancel()` only cancels an in-progress drag, so a lost pointer or disabled driver does not wipe a confirmed selection.
- **WorldXZ anchoring** - The press position is converted once through `ScreenToWorldPoint`; later pointer positions are projected with the same callback, so moving the camera mid-drag does not shift the selection start.
- **Additive / snap** - `Additive` is latched from `Shift`/`Ctrl` at press time; `SnapStep` applies to press, move and release positions.
- **Edge auto-scroll** - `AutoScrollVelocity` (pixels/second) is computed while the pointer is within `EdgeScrollMargin` of `Viewport`; the host is responsible for applying it to the camera and clearing it on release/cancel.
- **Driver** - `Update()` calls `Controller.Tick(inputSource)`; disabling the driver cancels an in-flight drag and hides its renderer while keeping a confirmed selection. `SetRenderer` hides the previous renderer and pushes the current snapshot to the new one.

## Samples

Import any sample from Package Manager (`Samples~/SelectionDemo<Backend>`):

- **Selection Demo (UGUI)**, **(ALINE)**, **(LineRenderer)**, **(RendererFeature)**, **(Shader)**, **(Shapes)**, **(SpriteRenderer)**, **(UIToolkit)** - hidden by default; drag creates up to eight recycled selection boxes; panel edits style, `Space` (Screen/WorldXZ), `Snap` and layering; `Clear` removes all boxes; Legacy ↔ Input System switching via the `Input` row or `Tab`.

Each demo folder includes a `README.md` with its scene layout, deterministic initial state and acceptance steps. The sample scenes are also mirrored in `Samples~/` of this package.

## License

MIT. See [LICENSE](./LICENSE).
