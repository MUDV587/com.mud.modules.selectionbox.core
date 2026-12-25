using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MUD.Modules.Box;
using MUD.Modules.Pointer;
using MUD.Modules.SelectionBox;
using MUD.Modules.Pointer.Input.Legacy;
using MUD.Modules.Pointer.Input.InputSystem;
using MUD.Modules.Box.Renderer.UIToolkit;

namespace MUD.Modules.SelectionBox.Samples
{
    /// <summary>
    /// Selection interaction demo (UIToolkit backend) with the uGUI control panel: drag on empty space
    /// to draw a selection; up to <see cref="anchorCount"/> confirmed boxes stay on screen and the
    /// slots recycle round-robin. Nothing is shown by default.
    ///
    /// Initialization order: Awake validates the serialized wiring and instantiates the anchor
    /// renderers under <see cref="anchorRoot"/> plus one extra instance used as the live drag preview;
    /// OnEnable wires the driver to that preview, resets the controller/anchors and subscribes to
    /// controller events; OnDisable unsubscribes and hides the live preview; OnDestroy destroys the
    /// generated anchors.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionDemoUIToolkit : MonoBehaviour
    {
        static readonly Color Panel2 = new Color(0.945f, 0.953f, 0.961f);
        static readonly Color TextMain = new Color(0.067f, 0.094f, 0.110f);
        static readonly Color Accent = new Color(0.275f, 0.655f, 0.345f);

        static readonly Color[] Swatches =
        {
            new Color(0.27f, 0.65f, 0.35f), new Color(0.20f, 0.70f, 1.00f), new Color(0.90f, 0.30f, 0.30f),
            new Color(0.95f, 0.75f, 0.20f), new Color(0.95f, 0.95f, 0.95f), new Color(0.10f, 0.12f, 0.14f),
        };

        [Serializable] public sealed class Row
        {
            public string key;
            public Button[] options;
            public Button minus, plus;
            public TMP_Text value;
            public Slider slider;
        }

        [Header("Scene wiring")]
        [Tooltip("选区锚点预制体资源（SelectionAnchor_UIToolkit.prefab），按 Anchor Count 实例化。")]
        [SerializeField] GameObject anchorPrefab;
        [Tooltip("运行时生成的锚点父节点（Gameplay/SelectionAnchors），便于统一清理。")]
        [SerializeField] Transform anchorRoot;
        [Tooltip("选区驱动组件（Main Camera 上），负责输入源、控制器与实时预览渲染器。")]
        [SerializeField] SelectionBoxDriver driver;
        [Tooltip("相机引用（Main Camera），用于 WorldXZ 投影、边缘自动滚动与相机复位。")]
        [SerializeField] Camera targetCamera;
        [Tooltip("UI Toolkit 渲染目标 UIDocument（Main Camera 上），运行时注入到生成的渲染器。")]
        [SerializeField] UnityEngine.UIElements.UIDocument uiDocument;
        [Tooltip("状态文本（面板底部），显示渲染器、空间、输入模式与选区状态。")]
        [SerializeField] TMP_Text stats;
        [Tooltip("参数面板的行列表（场景中静态搭建，键名对应 BindRow 分支）。")]
        [SerializeField] Row[] rows;
        [Tooltip("锚点渲染器数量（默认 8，即同时最多显示 8 个选区，槽位循环复用）。")]
        [SerializeField] int anchorCount = 8;

        [Header("Shared style")]
        [Tooltip("选区坐标空间：Screen（屏幕像素）或 WorldXZ（y=0 世界平面）。")]
        [SerializeField] BoxSpace space = BoxSpace.Screen;
        [Tooltip("切回 Screen 空间时恢复的默认选区矩形（屏幕像素）。")]
        [SerializeField] float x = 420f, y = 240f, w = 520f, h = 320f;
        [Tooltip("描边宽度、虚线线长/间隔、动画速度、圆角半径与描边内缩偏移（单位随空间变化）。")]
        [SerializeField] float strokeW = 2f, dash = 8f, gap = 4f, speed = 24f, cornerRadius = 0f, strokeOffset = 0f;
        [Tooltip("吸附步长（像素/世界单位）；0 表示不吸附。")]
        [SerializeField] float snapStep = 0f;
        [Tooltip("填充颜色（alpha 为 0 时关闭填充）。")]
        [SerializeField] Color fillColor = new Color(0.27f, 0.65f, 0.35f, 0.12f);
        [Tooltip("描边颜色（alpha 为 0 时关闭描边）。")]
        [SerializeField] Color strokeColor = new Color(0.16f, 0.49f, 0.23f, 1f);
        [Tooltip("填充 / 描边 / 虚线动画 / 边缘自动滚动 / Input System 启动开关。")]
        [SerializeField] bool fillOn = true, strokeOn = true, anim = false, autoScroll = true, useInputSystem = false;
        [Tooltip("线型（0 实线、1 虚线、2 点线）、虚线端点形状（0 Basic、1 Rounded）、填充/描边排序层。")]
        [SerializeField] int line = 0, dashShape = 0, fillOrder = -1, outlineOrder = 1;

        IBoxRenderer _live;
        IBoxRenderer[] _anchored;
        GameObject[] _anchorObjects;
        int _anchorIndex;
        BoxRectData[] _anchorRects;
        BoxStyle _style;
        BoxLayering _layering;
        LegacySelectionBoxInputSource _legacy;
        InputSystemSelectionBoxInputSource _inputSystem;
        string _lastEvent = "none";

        float PosStep => space == BoxSpace.Screen ? 10f : 0.2f;
        float StrokeStep => space == BoxSpace.Screen ? 0.5f : 0.01f;
        float DashStep => space == BoxSpace.Screen ? 1f : 0.05f;
        float CornerStep => space == BoxSpace.Screen ? 1f : 0.05f;
        float OffsetStep => space == BoxSpace.Screen ? 1f : 0.01f;
        float SpeedStep => space == BoxSpace.Screen ? 1f : 0.1f;

        void Awake()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }
            BuildAnchors();
            foreach (var row in rows) BindRow(row);
        }

        void OnEnable()
        {
            if (_anchored == null) return; // Awake 校验失败，错误已输出。
            _legacy = new LegacySelectionBoxInputSource();
            _inputSystem = new InputSystemSelectionBoxInputSource();
            if (driver != null)
            {
                driver.SetInputSource(useInputSystem ? (IPointerSource)_inputSystem : _legacy);
                driver.SetRenderer(_live);
                driver.Controller.Changed += OnChanged;
                driver.Controller.Confirmed += OnAreaConfirmed;
                driver.Controller.Cancelled += OnCancelled;
                driver.Controller.Clicked += OnClicked;
            }
            ClearAnchors();
            _lastEvent = "none";
            Apply();
        }

        void OnDisable()
        {
            if (driver == null) return;
            driver.Controller.Changed -= OnChanged;
            driver.Controller.Confirmed -= OnAreaConfirmed;
            driver.Controller.Cancelled -= OnCancelled;
            driver.Controller.Clicked -= OnClicked;
            driver.Controller.Reset();
            _live?.SetVisible(false);
        }

        void OnDestroy()
        {
            DestroyAnchors();
        }

        bool ValidateReferences()
        {
            bool ok = true;
            if (anchorPrefab == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] anchorPrefab is not assigned.", this); ok = false; }
            if (anchorRoot == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] anchorRoot is not assigned (Gameplay/SelectionAnchors).", this); ok = false; }
            if (driver == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] driver is not assigned (Main Camera).", this); ok = false; }
            if (targetCamera == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] targetCamera is not assigned (Main Camera).", this); ok = false; }
            if (anchorCount < 1) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] anchorCount must be at least 1.", this); ok = false; }
            if (rows == null || rows.Length == 0) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] rows is empty; the control panel is not wired.", this); ok = false; }
            else foreach (var row in rows) if (row == null || string.IsNullOrEmpty(row.key)) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] rows contains an empty entry.", this); ok = false; }
            if (stats == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] stats is not assigned.", this); ok = false; }
            if (uiDocument == null) { Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] uiDocument is not assigned (Main Camera).", this); ok = false; }
            return ok;
        }

        void BuildAnchors()
        {
            int count = Mathf.Max(1, anchorCount);
            _anchored = new IBoxRenderer[count];
            _anchorObjects = new GameObject[count + 1];
            _anchorRects = new BoxRectData[count];
            for (int i = 0; i < count; i++) _anchorRects[i] = BoxRectData.Hidden;
            for (int i = 0; i <= count; i++)
            {
                var go = Instantiate(anchorPrefab, anchorRoot);
                go.name = i < count ? anchorPrefab.name + "_" + i : "SelectionBoxLive";
                go.SetActive(true);
                var renderer = go.GetComponent(typeof(IBoxRenderer)) as IBoxRenderer;
                if (renderer == null) renderer = go.GetComponentInChildren(typeof(IBoxRenderer)) as IBoxRenderer;
                if (renderer == null)
                {
                    Debug.LogError($"[{nameof(SelectionDemoUIToolkit)}] prefab '{anchorPrefab.name}' has no IBoxRenderer component.", go);
                    continue;
                }
                ConfigureRenderer(renderer);
                renderer.SetVisible(false);
                _anchorObjects[i] = go;
                if (i < count) _anchored[i] = renderer;
                else _live = renderer; // 最后一个实例作为拖拽实时预览（等价于场景中的 SelectionBoxLive）。
            }
        }

        void ConfigureRenderer(IBoxRenderer renderer)
        {
            if (renderer is IWorldRectCapable world) world.ConfigureWorld(targetCamera, 0f);
            if (renderer is UIToolkitSelectionBoxRenderer toolkit) toolkit.ConfigureDocument(uiDocument);
        }

        void DestroyAnchors()
        {
            if (_anchorObjects == null) return;
            for (int i = 0; i < _anchorObjects.Length; i++)
            {
                if (_anchorObjects[i] != null) Destroy(_anchorObjects[i]);
                _anchorObjects[i] = null;
            }
            _anchorObjects = null;
            _anchored = null;
            _anchorRects = null;
        }

        void OnChanged(BoxRectData rect) => _lastEvent = "changed " + rect.State;
        void OnCancelled(BoxRectData rect) => _lastEvent = "cancelled";
        void OnClicked(Vector2 point) => _lastEvent = "clicked";

        void Update()
        {
            if (driver == null) return;

            if (UnityEngine.Input.GetKeyDown(KeyCode.Tab)) ToggleInput();

            var controller = driver.Controller;
            controller.Space = space;
            controller.SnapStep = snapStep;
            controller.ScreenToWorldPoint = space == BoxSpace.WorldXZ ? ScreenToWorldXZ : null;
            controller.Viewport = autoScroll ? new Rect(0f, 0f, Screen.width, Screen.height) : default;

            var overPanel = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            driver.enabled = !overPanel || controller.IsDragging;

            // Edge scroll: pan the camera by exactly the pointer velocity in pixels so the
            // world content stays under the pointer. Only meaningful in WorldXZ - in Screen
            // space the selection is screen-relative - and the controller keeps the drag
            // anchor fixed in world space, so the box does not drift while the camera moves.
            var velocity = controller.AutoScrollVelocity;
            if (velocity != Vector2.zero && space == BoxSpace.WorldXZ)
            {
                float worldPerPixel = 2f * targetCamera.orthographicSize / Mathf.Max(1f, Screen.height);
                targetCamera.transform.position += new Vector3(velocity.x, 0f, velocity.y) * (Time.deltaTime * worldPerPixel);
            }
        }

        void BindRow(Row row)
        {
            switch (row.key)
            {
                case "Space":
                    row.options[0].onClick.AddListener(() => SetSpace(BoxSpace.Screen));
                    row.options[1].onClick.AddListener(() => SetSpace(BoxSpace.WorldXZ));
                    break;
                case "Input":
                    row.options[0].onClick.AddListener(() => SetInputSystem(false));
                    row.options[1].onClick.AddListener(() => SetInputSystem(true));
                    break;
                case "Fill":
                    row.options[0].onClick.AddListener(() => { fillOn = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { fillOn = true; Apply(); });
                    break;
                case "Stroke":
                    row.options[0].onClick.AddListener(() => { strokeOn = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { strokeOn = true; Apply(); });
                    break;
                case "Style":
                    for (int i = 0; i < row.options.Length; i++) { int v = i; row.options[i].onClick.AddListener(() => { line = v; Apply(); }); }
                    break;
                case "Animate":
                    row.options[0].onClick.AddListener(() => { anim = false; Apply(); });
                    row.options[1].onClick.AddListener(() => { anim = true; Apply(); });
                    break;
                case "Actions":
                    row.options[0].onClick.AddListener(() => { ResetDefaults(); Apply(); });
                    break;
                case "Clear":
                    row.options[0].onClick.AddListener(ClearAnchors);
                    break;
                case "FillColor":
                    for (int i = 0; i < row.options.Length && i < Swatches.Length; i++)
                    {
                        int v = i;
                        row.options[i].onClick.AddListener(() => { fillColor = new Color(Swatches[v].r, Swatches[v].g, Swatches[v].b, fillColor.a); Apply(); });
                    }
                    break;
                case "StrokeColor":
                    for (int i = 0; i < row.options.Length && i < Swatches.Length; i++)
                    {
                        int v = i;
                        row.options[i].onClick.AddListener(() => { strokeColor = new Color(Swatches[v].r, Swatches[v].g, Swatches[v].b, strokeColor.a); Apply(); });
                    }
                    break;
                case "FillAlpha":
                    row.slider.onValueChanged.AddListener(v => { fillColor.a = v; Apply(); });
                    break;
                case "StrokeAlpha":
                    row.slider.onValueChanged.AddListener(v => { strokeColor.a = v; Apply(); });
                    break;
                case "X": BindNumeric(row, () => x, v => x = v, () => PosStep); break;
                case "Y": BindNumeric(row, () => y, v => y = v, () => PosStep); break;
                case "Width": BindNumeric(row, () => w, v => w = Mathf.Max(1f, v), () => PosStep); break;
                case "Height": BindNumeric(row, () => h, v => h = Mathf.Max(1f, v), () => PosStep); break;
                case "StrokeWidth": BindNumeric(row, () => strokeW, v => strokeW = Mathf.Max(0.001f, v), () => StrokeStep); break;
                case "Radius": BindNumeric(row, () => cornerRadius, v => cornerRadius = Mathf.Max(0f, v), () => CornerStep); break;
                case "Offset": BindNumeric(row, () => strokeOffset, v => strokeOffset = v, () => OffsetStep); break;
                case "Caps":
                    row.options[0].onClick.AddListener(() => { dashShape = 0; Apply(); });
                    row.options[1].onClick.AddListener(() => { dashShape = 1; Apply(); });
                    break;
                case "Dash": BindNumeric(row, () => dash, v => dash = Mathf.Max(0.001f, v), () => DashStep); break;
                case "Gap": BindNumeric(row, () => gap, v => gap = Mathf.Max(0.001f, v), () => DashStep); break;
                case "Speed": BindNumeric(row, () => speed, v => speed = v, () => SpeedStep); break;
                case "Snap": BindNumeric(row, () => snapStep, v => snapStep = Mathf.Clamp(v, 0f, 100f), () => 1f); break;
                case "FillOrder": BindNumeric(row, () => fillOrder, v => fillOrder = Mathf.RoundToInt(v), () => 1f); break;
                case "OutlineOrder": BindNumeric(row, () => outlineOrder, v => outlineOrder = Mathf.RoundToInt(v), () => 1f); break;
            }
        }

        void BindNumeric(Row row, Func<float> get, Action<float> set, Func<float> step)
        {
            row.minus.onClick.AddListener(() => { set(get() - step()); Apply(); });
            row.plus.onClick.AddListener(() => { set(get() + step()); Apply(); });
        }

        void Apply()
        {
            var style = space == BoxSpace.Screen ? BoxStyle.DefaultScreen : BoxStyle.DefaultWorld;
            style.FillEnabled = fillOn && fillColor.a > 0.001f;
            style.FillColor = fillColor;
            style.StrokeEnabled = strokeOn && strokeColor.a > 0.001f;
            style.StrokeColor = strokeColor;
            style.StrokeWidth = strokeW;
            style.StrokeSpace = space == BoxSpace.Screen ? StrokeSpace.ScreenPixels : StrokeSpace.WorldUnits;
            style.LineMode = (BoxLineMode)line;
            style.DashLength = dash; style.GapLength = gap;
            style.DashAnimated = anim; style.DashSpeed = speed;
            style.DashDirection = 1f; style.DashTimeSource = DashTimeSource.UnscaledDeltaTime;
            style.CornerRadius = cornerRadius;
            style.StrokeOffset = strokeOffset;
            style.DashShape = (DashShape)dashShape;

            _style = style;
            _layering = BoxLayering.SplitByOrder(0, fillOrder, outlineOrder);
            if (driver != null)
            {
                driver.Controller.Space = space;
                driver.Controller.ScreenToWorldPoint = space == BoxSpace.WorldXZ ? ScreenToWorldXZ : null;
                driver.ApplyStyle(style);
                driver.SetLayering(_layering);
            }

            if (_anchorRects != null)
                for (int i = 0; i < _anchorRects.Length; i++) ApplyAnchor(i);

            UpdateStats();
            RefreshDashRows();
        }

        Vector2? ScreenToWorldXZ(Vector2 screen)
            => BoxRenderMath.TryScreenToWorldXZ(targetCamera, screen, 0f, out var xz) ? xz : null;

        void ApplyAnchor(int index)
        {
            var renderer = _anchored != null ? _anchored[index] : null;
            if (renderer == null) return;
            var rect = _anchorRects[index];
            if (!rect.IsVisible) { renderer.SetVisible(false); return; }
            renderer.Apply(new BoxSnapshot
            {
                Rect = rect,
                Style = _style,
                Layering = _layering,
            });
        }

        void OnAreaConfirmed(BoxRectData rect)
        {
            if (_anchored == null || _anchored.Length == 0) return;
            int slot = _anchorIndex % _anchored.Length;
            _anchorRects[slot] = rect;
            ApplyAnchor(slot);
            _anchorIndex++;
            // The anchor slot now owns the confirmed rect; reset the controller so the live
            // drag preview hides and later style edits do not resurrect a duplicate box.
            if (driver != null) driver.Controller.Reset();
            else _live?.SetVisible(false);
            _lastEvent = "confirmed";
        }

        void ClearAnchors()
        {
            if (_anchored == null) return;
            for (int i = 0; i < _anchored.Length; i++)
            {
                if (_anchorRects != null) _anchorRects[i] = BoxRectData.Hidden;
                _anchored[i]?.SetVisible(false);
            }
            _anchorIndex = 0;
            if (driver != null) driver.Controller.Reset();
            _live?.SetVisible(false);
            _lastEvent = "cleared";
            UpdateStats();
        }

        void UpdateStats()
        {
            if (stats != null)
            {
                var c = driver != null ? driver.Controller : null;
                string rect = c != null ? c.Current.Rect.ToString() : "-";
                string additive = c != null && c.Additive ? "yes" : "no";
                string scroll = c != null ? c.AutoScrollVelocity.ToString("0") : "-";
                stats.text = $"Renderer: {(_live != null ? _live.GetType().Name : "(none)")}\nSpace: {space}  Input: {(useInputSystem ? "InputSystem" : "Legacy")}\nSelection: {rect}\nAdditive: {additive}  Snap: {snapStep:0.#}  Scroll: {scroll}\nLast: {_lastEvent}";
            }

            foreach (var row in rows)
            {
                if (row.value != null)
                    row.value.text = row.key switch
                    {
                        "X" => x.ToString("0.###"), "Y" => y.ToString("0.###"),
                        "Width" => w.ToString("0.###"), "Height" => h.ToString("0.###"),
                        "StrokeWidth" => strokeW.ToString("0.###"), "Dash" => dash.ToString("0.###"),
                        "Gap" => gap.ToString("0.###"), "Speed" => speed.ToString("0.###"),
                        "Radius" => cornerRadius.ToString("0.###"), "Offset" => strokeOffset.ToString("0.###"),
                        "Snap" => snapStep.ToString("0.###"),
                        "FillOrder" => fillOrder.ToString(), "OutlineOrder" => outlineOrder.ToString(),
                        _ => row.value.text,
                    };
                if (row.slider != null)
                    row.slider.SetValueWithoutNotify(row.key == "FillAlpha" ? fillColor.a : row.key == "StrokeAlpha" ? strokeColor.a : row.slider.value);

                if (row.options == null || row.options.Length == 0) continue;
                if (row.key is "Space" or "Input" or "Fill" or "Stroke" or "Style" or "Animate" or "Caps")
                {
                    int active = row.key switch
                    {
                        "Space" => (int)space, "Input" => useInputSystem ? 1 : 0, "Fill" => fillOn ? 1 : 0,
                        "Stroke" => strokeOn ? 1 : 0, "Style" => line, "Caps" => dashShape, _ => anim ? 1 : 0,
                    };
                    for (int i = 0; i < row.options.Length; i++)
                    {
                        row.options[i].GetComponent<Image>().color = i == active ? Accent : Panel2;
                        var t = row.options[i].GetComponentInChildren<TMP_Text>();
                        if (t != null) t.color = i == active ? Color.white : TextMain;
                    }
                }
            }
        }

        void RefreshDashRows()
        {
            bool dashed = line != 0;
            foreach (var row in rows)
            {
                if (row.key is not ("Dash" or "Gap" or "Animate" or "Speed" or "Caps")) continue;
                if (row.minus != null) row.minus.interactable = dashed;
                if (row.plus != null) row.plus.interactable = dashed;
                if (row.slider != null) row.slider.interactable = dashed;
                if (row.options != null) foreach (var b in row.options) b.interactable = dashed;
            }
        }

        void ToggleInput() => SetInputSystem(!useInputSystem);

        void SetInputSystem(bool next)
        {
            if (useInputSystem == next) return;
            useInputSystem = next;
            if (driver != null)
                driver.SetInputSource(useInputSystem ? (IPointerSource)_inputSystem : _legacy);
            _lastEvent = "input: " + (useInputSystem ? "InputSystem" : "Legacy");
            Apply();
        }

        void PositionCameraFor(BoxSpace next)
        {
            targetCamera.transform.SetPositionAndRotation(
                next == BoxSpace.WorldXZ ? new Vector3(0f, 20f, 0f) : new Vector3(0f, 0f, -10f),
                next == BoxSpace.WorldXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity);
        }

        void SetSpace(BoxSpace next)
        {
            if (space == next) return;
            PositionCameraFor(next);
            space = next;
            SetDefaultRect();
            Apply();
        }

        void SetDefaultRect()
        {
            if (space == BoxSpace.Screen)
            { x = 420; y = 240; w = 520; h = 320; if (strokeW < 0.5f) strokeW = 2f; if (dash < 1f) dash = 8f; if (gap < 1f) gap = 4f; if (speed < 5f) speed = 24f; }
            else
            { x = -2f; y = -1.5f; w = 4f; h = 3f; if (strokeW > 1f) strokeW = 0.05f; if (dash > 2f) dash = 0.3f; if (gap > 2f) gap = 0.15f; if (speed > 5f) speed = 0.8f; if (cornerRadius > 2f) cornerRadius = 0.5f; }
        }

        void ResetDefaults()
        {
            space = BoxSpace.Screen; fillOn = true; strokeOn = true; line = 0; anim = false; fillOrder = -1; outlineOrder = 1;
            cornerRadius = 0f; strokeOffset = 0f; dashShape = 0; snapStep = 0f;
            fillColor = new Color(0.27f, 0.65f, 0.35f, 0.12f); strokeColor = new Color(0.16f, 0.49f, 0.23f, 1f);
            dash = 8f; gap = 4f; speed = 24f;
            PositionCameraFor(space);
            SetDefaultRect();
        }
    }
}
