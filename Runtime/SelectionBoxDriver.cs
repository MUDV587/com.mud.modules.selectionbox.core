using UnityEngine;

using MUD.Modules.Box;
using MUD.Modules.Pointer;
namespace MUD.Modules.SelectionBox
{
    /// <summary>
    /// Wires an input source, controller, and renderer. Assign components implementing
    /// <see cref="IPointerSource"/> and <see cref="IBoxRenderer"/>.
    /// </summary>
    [AddComponentMenu("MUD/SelectionBox/Selection Box Driver")]
    public sealed class SelectionBoxDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MonoBehaviour inputSourceBehaviour;
        [SerializeField] private MonoBehaviour rendererBehaviour;
        [SerializeField] private Camera worldCamera;

        [Header("Behavior")]
        [SerializeField] private BoxSpace space = BoxSpace.Screen;
        [SerializeField] private float dragThresholdPixels = 4f;
        [Tooltip("World-space Y of the XZ ground plane (used when Space = WorldXZ).")]
        [SerializeField] private float worldY = 0f;
        [SerializeField] private BoxStyle style = default;
        [SerializeField] private bool useDefaultStyle = true;

        private readonly SelectionBoxController _controller = new SelectionBoxController();
        private IPointerSource _input;
        private IBoxRenderer _renderer;

        public SelectionBoxController Controller => _controller;
        public BoxSnapshot CurrentSnapshot { get; private set; }

        private void Awake()
        {
            // Keep sources injected by other components' OnEnable, which may run before this Awake.
            _input ??= inputSourceBehaviour as IPointerSource;
            _renderer ??= rendererBehaviour as IBoxRenderer;
        }

        private void OnEnable()
        {
            SyncController();
            _controller.Changed += OnChanged;
            _controller.Confirmed += OnConfirmed;
            _controller.Cancelled += OnCancelled;
            PushSnapshot(_controller.Current);
        }

        private void OnDisable()
        {
            _controller.Changed -= OnChanged;
            _controller.Confirmed -= OnConfirmed;
            _controller.Cancelled -= OnCancelled;
            // Drop an in-flight drag (or a press below the threshold), but keep a confirmed
            // selection so re-enabling the driver restores it.
            if (_controller.ActivePointerId != int.MinValue || _controller.IsDragging) _controller.Cancel();
            _renderer?.SetVisible(false);
        }

        private void Update() => _controller.Tick(_input);

        public void SetInputSource(IPointerSource source) => _input = source;

        public void SetRenderer(IBoxRenderer renderer)
        {
            if (!ReferenceEquals(_renderer, renderer)) _renderer?.SetVisible(false);
            _renderer = renderer;
            SyncController();
            PushSnapshot(_controller.Current);
        }

        public void ApplyStyle(BoxStyle newStyle)
        {
            style = newStyle;
            useDefaultStyle = false;
            PushSnapshot(_controller.Current);
        }

        public void SetLayering(BoxLayering layering)
        {
            var snap = CurrentSnapshot;
            snap.Layering = layering;
            CurrentSnapshot = snap;
            _renderer?.Apply(snap);
            if (_renderer is ISpriteLayeredCapable layered) layered.SetLayering(layering);
        }

        private void SyncController()
        {
            _controller.Space = space;
            _controller.DragThresholdPixels = dragThresholdPixels;
            _controller.ScreenToWorldPoint = space == BoxSpace.WorldXZ && worldCamera != null ? ScreenToWorldXZ : null;

            if (useDefaultStyle)
                style = space == BoxSpace.Screen ? BoxStyle.DefaultScreen : BoxStyle.DefaultWorld;

            if (_renderer is IWorldRectCapable world)
                world.ConfigureWorld(worldCamera, worldY);
        }

        private Vector2? ScreenToWorldXZ(Vector2 screen)
            => BoxRenderMath.TryScreenToWorldXZ(worldCamera, screen, worldY, out var xz) ? xz : null;

        private void OnChanged(BoxRectData rect) => PushSnapshot(rect);
        // Push the controller's current state rather than the event payload: a Confirmed
        // subscriber (demo scripts do this) may call Controller.Reset() inside the event,
        // and the stale Confirmed rect must not be pushed back to the renderer afterwards.
        private void OnConfirmed(BoxRectData rect) => PushSnapshot(_controller.Current);
        private void OnCancelled(BoxRectData rect) => PushSnapshot(rect);

        private void PushSnapshot(BoxRectData rect)
        {
            var snapshot = new BoxSnapshot
            {
                Rect = rect,
                Style = style,
                Layering = CurrentSnapshot.Layering,
            };
            CurrentSnapshot = snapshot;
            _renderer?.Apply(snapshot);
        }
    }
}
