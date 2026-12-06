namespace MUD.Modules.SelectionBox
{
    /// <summary>Lifecycle of a selection rect. Only Dragging/Confirmed are rendered.</summary>
    public enum SelectionBoxState
    {
        Hidden = 0,
        Dragging = 1,
        Confirmed = 2,
        Cancelled = 3,
    }

    /// <summary>
    /// Coordinate space of <see cref="SelectionBoxRectData.Rect"/>.
    /// <list type="bullet">
    /// <item><see cref="Screen"/>: Unity screen pixels, origin bottom-left.</item>
    /// <item><see cref="WorldXZ"/>: world-space rect on the XZ ground plane; Rect.x→X, Rect.y→Z, at <c>worldY</c>.</item>
    /// </list>
    /// </summary>
    public enum SelectionBoxSpace
    {
        Screen = 0,
        WorldXZ = 1,
    }

    public enum PointerDeviceType
    {
        Unknown = 0,
        Mouse = 1,
        Touch = 2,
        Pen = 3,
    }

    /// <summary>Unit for <see cref="SelectionBoxStyle.StrokeWidth"/> and dash lengths.</summary>
    public enum StrokeSpace
    {
        ScreenPixels = 0,
        WorldUnits = 1,
    }

    /// <summary>Outline style. <see cref="Custom"/> == dashed with caller-supplied dash/gap lengths.</summary>
    public enum SelectionBoxLineMode
    {
        Solid = 0,
        Dashed = 1,
        Dotted = 2,
        Custom = 3,
    }

    /// <summary>Clock used to advance animated dashes.</summary>
    public enum DashTimeSource
    {
        DeltaTime = 0,
        UnscaledDeltaTime = 1,
        /// <summary>No automatic advance; only <see cref="SelectionBoxStyle.DashOffset"/> is used.</summary>
        Manual = 2,
    }
}
