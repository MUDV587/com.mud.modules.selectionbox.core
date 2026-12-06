using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>Feature flags a renderer can report via <see cref="ISelectionBoxRenderer.Supports"/>.</summary>
    [System.Flags]
    public enum SelectionBoxFeature
    {
        None = 0,
        Screen = 1 << 0,
        WorldXZ = 1 << 1,
        Fill = 1 << 2,
        Stroke = 1 << 3,
        CornerRadius = 1 << 4,
        DashedStroke = 1 << 5,
        AnimatedDash = 1 << 6,
        ScreenPixelStroke = 1 << 7,
        WorldUnitStroke = 1 << 8,
        Layering = 1 << 9,
        NineSlice = 1 << 10,
    }

    /// <summary>Render in a screen-space overlay.</summary>
    public interface IScreenOverlayCapable
    {
        void ConfigureScreenOverlay(Canvas canvas);
    }

    /// <summary>Render in world space on the XZ ground plane at <paramref name="worldY"/>.</summary>
    public interface IWorldRectCapable
    {
        void ConfigureWorld(Camera worldCamera, float worldY = 0f);
    }

    public interface IStyleCapable
    {
        void SetStyle(SelectionBoxStyle style);
    }

    public interface IDashAnimatedCapable
    {
        void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource);
    }

    /// <summary>Sorting/layering control for fill and outline.</summary>
    public interface ISpriteLayeredCapable
    {
        void SetLayering(SelectionBoxLayering layering);
    }

    /// <summary>9-slice border sprite. <paramref name="border"/> (L,B,R,T px) overrides the sprite's own border.</summary>
    public interface INineSliceCapable
    {
        void SetNineSlice(Sprite sprite, Vector4 border);
    }
}
