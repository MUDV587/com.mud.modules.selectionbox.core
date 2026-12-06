using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>
    /// Unified appearance for every renderer. Opacity multiplies both fill and stroke alpha.
    /// CornerRadius is in the rect's own units (screen px for Screen, world units for WorldXZ); it is clamped to half the smaller side.
    /// </summary>
    public struct SelectionBoxStyle
    {
        public Color FillColor;
        public bool FillEnabled;

        public Color StrokeColor;
        public bool StrokeEnabled;
        public float StrokeWidth;
        public StrokeSpace StrokeSpace;
        public SelectionBoxLineMode LineMode;

        // Dash (lengths share StrokeSpace; DashScale multiplies length+gap)
        public float DashLength;
        public float GapLength;
        public float DashOffset;
        public float DashScale;

        // Dash animation
        public bool DashAnimated;
        public float DashSpeed;      // dash units per second
        public float DashDirection;  // +1 or -1
        public DashTimeSource DashTimeSource;

        public float CornerRadius;
        public float OpacityMultiplier; // default 1; clamped to [0,1]

        public static SelectionBoxStyle DefaultScreen => new SelectionBoxStyle
        {
            FillEnabled = true,
            FillColor = new Color(0.2f, 0.7f, 1f, 0.12f),
            StrokeEnabled = true,
            StrokeColor = new Color(0.2f, 0.7f, 1f, 1f),
            StrokeWidth = 2f,
            StrokeSpace = StrokeSpace.ScreenPixels,
            LineMode = SelectionBoxLineMode.Solid,
            DashLength = 8f,
            GapLength = 4f,
            DashOffset = 0f,
            DashScale = 1f,
            DashAnimated = false,
            DashSpeed = 24f,
            DashDirection = 1f,
            DashTimeSource = DashTimeSource.UnscaledDeltaTime,
            CornerRadius = 0f,
            OpacityMultiplier = 1f,
        };

        public static SelectionBoxStyle DefaultWorld => new SelectionBoxStyle
        {
            FillEnabled = true,
            FillColor = new Color(0.2f, 0.7f, 1f, 0.10f),
            StrokeEnabled = true,
            StrokeColor = new Color(0.2f, 0.9f, 1f, 1f),
            StrokeWidth = 0.03f,
            StrokeSpace = StrokeSpace.WorldUnits,
            LineMode = SelectionBoxLineMode.Solid,
            DashLength = 0.25f,
            GapLength = 0.12f,
            DashOffset = 0f,
            DashScale = 1f,
            DashAnimated = false,
            DashSpeed = 0.5f,
            DashDirection = 1f,
            DashTimeSource = DashTimeSource.UnscaledDeltaTime,
            CornerRadius = 0f,
            OpacityMultiplier = 1f,
        };

        public SelectionBoxStyle WithOpacity(float opacity)
        {
            var copy = this;
            copy.OpacityMultiplier = Mathf.Clamp01(opacity);
            return copy;
        }
    }
}
