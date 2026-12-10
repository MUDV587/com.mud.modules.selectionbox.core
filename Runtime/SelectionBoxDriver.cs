using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>
    /// Wires an input source, controller, and renderer. Assign components implementing
    /// <see cref="ISelectionBoxInputSource"/> and <see cref="ISelectionBoxRenderer"/>.
    /// </summary>
    [AddComponentMenu("MUD/SelectionBox/Selection Box Driver")]
    public sealed class SelectionBoxDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MonoBehaviour inputSourceBehaviour;
        [SerializeField] private MonoBehaviour rendererBehaviour;
        [SerializeField] private Camera worldCamera;

        [Header("Behavior")]
        [SerializeField] private SelectionBoxSpace space = SelectionBoxSpace.Screen;
        [SerializeField] private float dragThresholdPixels = 4f;
        [Tooltip("World-space Y of the XZ ground plane (used when Space = WorldXZ).")]
        [SerializeField] private float worldY = 0f;
        [SerializeField] private SelectionBoxStyle style = default;
        [SerializeField] private bool useDefaultStyle = true;

        private readonly SelectionBoxController _controller = new SelectionBoxController();
        private ISelectionBoxInputSource _input;
        private ISelectionBoxRenderer _renderer;

        public SelectionBoxController Controller => _controller;
        public SelectionBoxSnapshot CurrentSnapshot { get; private set; }

        private void Awake()
        {
            _input = inputSourceBehaviour as ISelectionBoxInputSource;
            _renderer = rendererBehaviour as ISelectionBoxRenderer;
        }

        private void OnEnable()
        {
            SyncController();
            _controller.Changed += OnChanged;
            _controller.Confirmed += OnConfirmed;
            _controller.Cancelled += OnCancelled;
        }

        private void OnDisable()
        {
            _controller.Changed -= OnChanged;
            _controller.Confirmed -= OnConfirmed;
            _controller.Cancelled -= OnCancelled;
        }

        private void Update() => _controller.Tick(_input);

        public void SetInputSource(ISelectionBoxInputSource source) => _input = source;
        public void SetRenderer(ISelectionBoxRenderer renderer) { _renderer = renderer; SyncController(); }

        public void ApplyStyle(SelectionBoxStyle newStyle)
        {
            style = newStyle;
            useDefaultStyle = false;
            PushSnapshot(_controller.Current);
        }

        public void SetLayering(SelectionBoxLayering layering)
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
            _controller.ScreenToWorldPoint = space == SelectionBoxSpace.WorldXZ && worldCamera != null ? ScreenToWorldXZ : null;

            if (useDefaultStyle)
                style = space == SelectionBoxSpace.Screen ? SelectionBoxStyle.DefaultScreen : SelectionBoxStyle.DefaultWorld;

            if (_renderer is IWorldRectCapable world)
                world.ConfigureWorld(worldCamera, worldY);
        }

        private Vector2? ScreenToWorldXZ(Vector2 screen)
            => SelectionBoxRenderMath.TryScreenToWorldXZ(worldCamera, screen, worldY, out var xz) ? xz : null;

        private void OnChanged(SelectionBoxRectData rect) => PushSnapshot(rect);
        private void OnConfirmed(SelectionBoxRectData rect) => PushSnapshot(rect);
        private void OnCancelled(SelectionBoxRectData rect) => PushSnapshot(rect);

        private void PushSnapshot(SelectionBoxRectData rect)
        {
            var snapshot = new SelectionBoxSnapshot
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
