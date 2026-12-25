# Selection Demo (RendererFeature)

## 场景元信息

| 项 | 内容 |
|----|------|
| 场景名称 | Selection Demo (RendererFeature) |
| 路径 | `Assets/Samples/MUD.Modules.SelectionBox.Core/0.1.0/Selection Demo (RendererFeature)/Scenes/Selection Demo (RendererFeature).unity` |
| 包内镜像 | `Packages/com.mud.modules.selectionbox.core/Samples~/SelectionDemoRendererFeature` |
| 目标 / 展示内容 | 使用 RendererFeature 后端演示选区创建：默认不显示，拖拽创建选区，最多同时显示 8 个并循环复用槽位；支持 Legacy / Input System 切换 |
| 负责人 | 示例场景（未指定） |
| 关联需求/任务 | Box / SelectionBox 示例场景 |
| 依赖项 | `com.mud.modules.selectionbox.core`、`com.mud.modules.pointer`、`com.mud.modules.box.renderer.rendererfeature`、TextMeshPro、URP |
| 起始模板/基线 | 无（场景层级遵循 `docs/SceneCreationSpec.md`） |
| 确定性输入 | 无随机；锚点数量 `anchorCount = 8`，默认矩形 `(420, 240, 520, 320)`（Screen 空间） |

## 如何打开与运行

1. 在 Unity 中打开 `Assets/Samples/MUD.Modules.SelectionBox.Core/0.1.0/Selection Demo (RendererFeature)/Scenes/Selection Demo (RendererFeature).unity`。
2. 点击 Play。进入时场景中**不显示任何选区**（8 个锚点与实时预览渲染器均隐藏）。

## 场景结构

```
SceneRoot
├── Environment
│   └── Directional Light
├── Gameplay
│   └── SelectionAnchors         # 运行时由 SelectionAnchor_RendererFeature.prefab 实例化 Anchor_0..7 + SelectionBoxLive
├── UI
│   └── RendererFeatureDemoUI
└── Systems
    ├── Main Camera              # Camera + 相机脚本 + SelectionBoxDriver + URP 数据
    ├── EventSystem
    └── DemoController           # SelectionDemoRendererFeature（场景入口）
```

- 入口组件：`Systems/DemoController` 上的 `SelectionDemoRendererFeature`。初始化顺序：`Awake` 校验引用（缺失时 `Debug.LogError` 并禁用组件）→ 由 `anchorPrefab` 实例化 `anchorCount + 1` 个渲染器到 `anchorRoot`（前 8 个为确认槽位 `Anchor_0..7`，最后一个为拖拽实时预览 `SelectionBoxLive`）→ 绑定面板行；`OnEnable` 订阅控制器事件并复位槽位；`OnDisable` 取消拖拽并隐藏实时预览；`OnDestroy` 销毁生成的锚点对象。
- 渲染器组件：`RendererFeatureSelectionBoxRenderer`；相机由 `IWorldRectCapable.ConfigureWorld` 在创建点注入。

## 预期操作方式

- 在空白区域按住左键拖动：实时预览选区；松开后确认，占用一个槽位并保留在屏幕上。
- 连续创建第 9 个选区时，覆盖最旧的槽位（`slot = confirmedCount % 8`），屏幕上始终最多 8 个。
- 右侧面板：样式、`Space`（Screen / WorldXZ）、`Snap`、排序层等；`Clear` 清空所有已确认选区并复位槽位；`Actions`（Reset）恢复默认参数。
- `Input` 行或 `Tab` 键：在 Legacy Input 与 Input System 之间切换。
- 相机：中键拖动平移，滚轮缩放，`R` 重置视角；WorldXZ 下拖到视口边缘会按指针速度平移相机（`autoScroll`）。

## 首屏确定结果

- 场景中无可见选区（8 个锚点与实时预览均 `SetVisible(false)`）。
- 状态栏：`Space: Screen`、`Input: Legacy`、`Selection: (0.00, 0.00, 0.00, 0.00)`、`Last: none`。
- 面板行：`Space`、`Header_Fill`、`Fill`、`FillColor`、`FillAlpha`、`Header_Stroke`、`Header_Dash`、`Stroke`、`StrokeColor`、`StrokeAlpha`、`StrokeWidth`、`Offset`、`Radius`、`Style`、`Dash`、`Gap`、`Animate`、`Speed`、`Header_Layering`、`FillOrder`、`OutlineOrder`、`Actions`、`Clear`、`Caps`、`Input`、`Snap`。

## 最小验收步骤

1. 打开场景并 Play：场景中不应出现任何选区框。
2. 在空白处按住左键拖动并松开：出现 1 个选区框；再次拖动创建第 2 个：同时显示 2 个。
3. 连续创建到第 9 个：屏幕上仍为 8 个，第 1 个位置被第 9 个替换（槽位循环）。
4. 点击 `Clear`：所有选区消失，状态栏 `Last: cleared`；再次拖动可从槽位 0 重新开始。
5. 按 `Tab` 切到 Input System，再拖动创建一个选区：仍能正常显示与回收；再按 `Tab` 切回 Legacy。

**预期结果：** 以上 5 步全部成立，控制台无错误/警告。

## 已知问题与限制

- 相机平移/缩放、`Tab` 切换与 `R` 重置使用 Legacy `Input`（项目 Active Input Handling 为 Both）。
- 9 个渲染器实例（8 槽位 + 1 实时预览）在 `Awake` 中由 `SelectionAnchor_RendererFeature.prefab` 实例化到 `anchorRoot`，未在场景中手工摆放；场景级引用（`targetCamera` 等）由 `DemoController` 在创建点注入。
- `SelectionBoxDriver.rendererBehaviour` 在场景中为空，由入口组件在 `OnEnable` 通过 `SetRenderer` 注入实时预览渲染器（该对象为运行时生成，无法静态引用）。
