using UnityEngine;

namespace MUD.Modules.SelectionBox
{
    /// <summary>Shared geometry/color math so every backend resolves style and space identically.</summary>
    public static class SelectionBoxRenderMath
    {
        public const float MinSize = 0.0001f;

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Apply opacity multiplier to a color's alpha.</summary>
        public static Color WithOpacity(Color c, float opacity)
        {
            c.a *= Clamp01(opacity);
            return c;
        }

        /// <summary>Clamped opacity from style (default styles set 1).</summary>
        public static float ResolveOpacity(in SelectionBoxStyle style) => Clamp01(style.OpacityMultiplier);

        /// <summary>Corner radius clamped to [0, min(w,h)/2].</summary>
        public static float ResolveCornerRadius(in SelectionBoxStyle style, float width, float height)
        {
            float max = 0.5f * Mathf.Min(width, height);
            return Mathf.Clamp(style.CornerRadius, 0f, max < 0f ? 0f : max);
        }

        // ---------- Screen <-> world on XZ ground plane (Y = worldY) ----------

        /// <summary>Intersect a screen pixel with the world XZ plane at <paramref name="worldY"/>. Output XZ.</summary>
        public static bool TryScreenToWorldXZ(Camera cam, Vector2 screen, float worldY, out Vector2 xz)
        {
            xz = Vector2.zero;
            if (cam == null) return false;

            var ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            var plane = new Plane(Vector3.up, new Vector3(0f, worldY, 0f));
            if (plane.Raycast(ray, out float enter))
            {
                var p = ray.GetPoint(enter);
                xz = new Vector2(p.x, p.z);
                return true;
            }

            // Fallback: project at a sensible distance, then flatten to the plane.
            float dist = Mathf.Abs(cam.transform.position.y - worldY);
            if (dist < 0.01f) dist = 10f;
            var wp = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, dist));
            xz = new Vector2(wp.x, wp.z);
            return true;
        }

        /// <summary>Convert a screen-pixel rect to a world XZ rect at <paramref name="worldY"/>.</summary>
        public static Rect ScreenRectToWorldXZ(Camera cam, Rect screen, float worldY)
        {
            bool okA = TryScreenToWorldXZ(cam, new Vector2(screen.xMin, screen.yMin), worldY, out var a);
            bool okB = TryScreenToWorldXZ(cam, new Vector2(screen.xMax, screen.yMax), worldY, out var b);
            if (!okA && !okB) return new Rect(0f, 0f, 0f, 0f);
            var min = Vector2.Min(a, b);
            var max = Vector2.Max(a, b);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // ---------- Pixel density ----------

        /// <summary>Screen pixels per world unit measured on the XZ plane through <paramref name="worldPos"/>.</summary>
        public static float PixelsPerUnitOnXZ(Camera cam, Vector3 worldPos)
        {
            if (cam == null) return 1f;
            var p0 = cam.WorldToScreenPoint(worldPos);
            // measure a 1-unit step along world X on the plane
            var p1 = cam.WorldToScreenPoint(worldPos + Vector3.right);
            float d = (p1 - p0).magnitude;
            return d > MinSize ? d : 1f;
        }

        /// <summary>Screen pixels per world unit for a camera-facing quad at <paramref name="worldPos"/>.</summary>
        public static float PixelsPerUnitFacingCamera(Camera cam, Vector3 worldPos, float screenDistance)
        {
            if (cam == null) return 1f;
            if (cam.orthographic)
                return Screen.height / Mathf.Max(MinSize, cam.orthographicSize * 2f);

            float dist = Mathf.Abs(Vector3.Dot(worldPos - cam.transform.position, cam.transform.forward));
            if (dist < 0.01f) dist = screenDistance;
            float frustumHeight = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return frustumHeight > MinSize ? Screen.height / frustumHeight : 1f;
        }

        /// <summary>Convert a stroke/dash length to rect units given <see cref="StrokeSpace"/>.</summary>
        public static float LengthInRectUnits(float value, StrokeSpace space, float pixelsPerUnit)
        {
            if (value <= 0f) return 0f;
            if (space == StrokeSpace.ScreenPixels && pixelsPerUnit > MinSize)
                return value / pixelsPerUnit;
            return value;
        }
    }
}
