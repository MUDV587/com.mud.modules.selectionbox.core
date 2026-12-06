using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>Shader property ids + style→material mapping shared by the shader and URP backends.</summary>
    public static class SelectionBoxMaterial
    {
        public const string ShaderName = "MUD/SelectionBox/Rect";

        public static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        public static readonly int StrokeColorId = Shader.PropertyToID("_StrokeColor");
        public static readonly int FillEnabledId = Shader.PropertyToID("_FillEnabled");
        public static readonly int StrokeEnabledId = Shader.PropertyToID("_StrokeEnabled");
        public static readonly int StrokeWidthId = Shader.PropertyToID("_StrokeWidth");
        public static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
        public static readonly int RectSizeId = Shader.PropertyToID("_RectSize");
        public static readonly int DashParamsId = Shader.PropertyToID("_DashParams");
        public static readonly int DashScaleId = Shader.PropertyToID("_DashScale");
        public static readonly int DashAnimatedId = Shader.PropertyToID("_DashAnimated");
        public static readonly int DashSpeedId = Shader.PropertyToID("_DashSpeed");
        public static readonly int DashDirectionId = Shader.PropertyToID("_DashDirection");
        public static readonly int DashTimeSourceId = Shader.PropertyToID("_DashTimeSource");
        public static readonly int ModeId = Shader.PropertyToID("_Mode");

        /// <summary>Resolve style into shader-ready values for a rendered rect of <paramref name="rectSize"/> (world units).</summary>
        public struct Resolved
        {
            public Color Fill;
            public Color Stroke;
            public float FillEnabled;
            public float StrokeEnabled;
            public float StrokeWidth;   // rect units
            public float CornerRadius;  // rect units
            public Vector4 RectSize;
            public Vector4 DashParams;  // length,gap,offset,enabled (rect units)
            public float DashScale;
            public float DashAnimated;
            public float DashSpeed;
            public float DashDirection;
            public float DashTimeSource;
        }

        public static Resolved Resolve(in SelectionBoxStyle style, Vector2 rectSize, float pixelsPerUnit)
        {
            float opacity = SelectionBoxRenderMath.ResolveOpacity(style);
            float ppu = pixelsPerUnit > SelectionBoxRenderMath.MinSize ? pixelsPerUnit : 1f;
            float sizeX = Mathf.Max(SelectionBoxRenderMath.MinSize, rectSize.x);
            float sizeY = Mathf.Max(SelectionBoxRenderMath.MinSize, rectSize.y);
            bool px = style.StrokeSpace == StrokeSpace.ScreenPixels;

            // stroke width -> rect units
            float strokeWorld = Mathf.Max(0f, style.StrokeWidth) / (px ? ppu : 1f);

            // corner radius -> rect units, clamped
            float corner = style.CornerRadius / (px ? ppu : 1f);
            float maxCorner = 0.5f * Mathf.Min(sizeX, sizeY);
            corner = Mathf.Clamp(corner, 0f, maxCorner < 0f ? 0f : maxCorner);

            // dash -> rect units
            bool dashed = style.LineMode != SelectionBoxLineMode.Solid;
            float dashLen = style.DashLength;
            float gapLen = style.GapLength;
            if (style.LineMode == SelectionBoxLineMode.Dotted)
            {
                dashLen = Mathf.Max(0.0001f, strokeWorld);
                gapLen = Mathf.Max(0.0001f, strokeWorld * 1.5f);
            }
            if (px) { dashLen /= ppu; gapLen /= ppu; }

            return new Resolved
            {
                Fill = SelectionBoxRenderMath.WithOpacity(style.FillColor, opacity),
                Stroke = SelectionBoxRenderMath.WithOpacity(style.StrokeColor, opacity),
                FillEnabled = style.FillEnabled ? 1f : 0f,
                StrokeEnabled = style.StrokeEnabled ? 1f : 0f,
                StrokeWidth = Mathf.Max(0.00001f, strokeWorld),
                CornerRadius = corner,
                RectSize = new Vector4(sizeX, sizeY, 0f, 0f),
                DashParams = new Vector4(Mathf.Max(0.0001f, dashLen), Mathf.Max(0.0001f, gapLen), style.DashOffset, dashed ? 1f : 0f),
                DashScale = Mathf.Max(0.0001f, style.DashScale),
                DashAnimated = style.DashAnimated ? 1f : 0f,
                DashSpeed = style.DashSpeed,
                DashDirection = style.DashDirection == 0f ? 1f : Mathf.Sign(style.DashDirection),
                DashTimeSource = (float)style.DashTimeSource,
            };
        }

        public static void Apply(Material material, in Resolved r, float mode)
        {
            material.SetColor(FillColorId, r.Fill);
            material.SetColor(StrokeColorId, r.Stroke);
            material.SetFloat(FillEnabledId, r.FillEnabled);
            material.SetFloat(StrokeEnabledId, r.StrokeEnabled);
            material.SetFloat(StrokeWidthId, r.StrokeWidth);
            material.SetFloat(CornerRadiusId, r.CornerRadius);
            material.SetVector(RectSizeId, r.RectSize);
            material.SetVector(DashParamsId, r.DashParams);
            material.SetFloat(DashScaleId, r.DashScale);
            material.SetFloat(DashAnimatedId, r.DashAnimated);
            material.SetFloat(DashSpeedId, r.DashSpeed);
            material.SetFloat(DashDirectionId, r.DashDirection);
            material.SetFloat(DashTimeSourceId, r.DashTimeSource);
            material.SetFloat(ModeId, mode);
        }

        public static void Apply(UnityEngine.MaterialPropertyBlock block, in Resolved r, float mode)
        {
            block.SetColor(FillColorId, r.Fill);
            block.SetColor(StrokeColorId, r.Stroke);
            block.SetFloat(FillEnabledId, r.FillEnabled);
            block.SetFloat(StrokeEnabledId, r.StrokeEnabled);
            block.SetFloat(StrokeWidthId, r.StrokeWidth);
            block.SetFloat(CornerRadiusId, r.CornerRadius);
            block.SetVector(RectSizeId, r.RectSize);
            block.SetVector(DashParamsId, r.DashParams);
            block.SetFloat(DashScaleId, r.DashScale);
            block.SetFloat(DashAnimatedId, r.DashAnimated);
            block.SetFloat(DashSpeedId, r.DashSpeed);
            block.SetFloat(DashDirectionId, r.DashDirection);
            block.SetFloat(DashTimeSourceId, r.DashTimeSource);
            block.SetFloat(ModeId, mode);
        }
    }
}

