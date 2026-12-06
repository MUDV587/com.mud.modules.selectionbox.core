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
        private Camera _cachedMainCamera;

        public SelectionBoxController Controller => _controller;
        public SelectionBoxSnapshot CurrentSnapshot { get; private set; }

        private Camera WorldCamera
        {
            get
            {
                if (worldCamera != null) return worldCamera;
                if (_cachedMainCamera != null) return _cachedMainCamera;
                return _cachedMainCamera = Camera.main;
            }
        }

        private void Awake()
        {
            ResolveRefs();
            SyncController();
        }

        private void OnEnable()
        {
            ResolveRefs();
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

        private void Update()
        {
            if (_input == null) ResolveRefs();
            if (_input != null)
                _controller.Tick(_input);
        }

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

        private void ResolveRefs()
        {
            if (_input == null && inputSourceBehaviour != null) _input = inputSourceBehaviour as ISelectionBoxInputSource;
            if (_renderer == null && rendererBehaviour != null) _renderer = rendererBehaviour as ISelectionBoxRenderer;

            if (_input == null)
            {
                foreach (var mb in GetComponents<MonoBehaviour>())
                {
                    if (mb is ISelectionBoxInputSource src) { _input = src; break; }
                }
            }
            if (_renderer == null)
            {
                foreach (var mb in GetComponents<MonoBehaviour>())
                {
                    if (mb is ISelectionBoxRenderer r) { _renderer = r; break; }
                }
            }
        }

        private void SyncController()
        {
            _controller.Space = space;
            _controller.DragThresholdPixels = dragThresholdPixels;
            _controller.ScreenToWorldPoint = space == SelectionBoxSpace.WorldXZ ? ScreenToWorldXZ : null;

            if (useDefaultStyle)
                style = space == SelectionBoxSpace.Screen ? SelectionBoxStyle.DefaultScreen : SelectionBoxStyle.DefaultWorld;

            if (_renderer is IWorldRectCapable world)
                world.ConfigureWorld(WorldCamera, worldY);
        }

        private Vector2 ScreenToWorldXZ(Vector2 screen)
        {
            if (SelectionBoxRenderMath.TryScreenToWorldXZ(WorldCamera, screen, worldY, out var xz))
                return xz;
            return screen;
        }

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
