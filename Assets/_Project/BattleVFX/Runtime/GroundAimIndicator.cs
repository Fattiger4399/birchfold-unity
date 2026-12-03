using UnityEngine;
using UnityEngine.Rendering;

namespace Sin.BattleVfx
{
    public enum AimShape { Circle, Channel, Arc }

    [RequireComponent(typeof(LineRenderer))]
    public sealed class GroundAimIndicator : MonoBehaviour
    {
        MaterialPropertyBlock properties;

        public void DrawPath(Vector3[] points, Material material, Color color, bool dashed)
        {
            var line = Prepare(material, color, dashed);
            line.loop = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        LineRenderer Prepare(Material material, Color color, bool dashed)
        {
            var line = GetComponent<LineRenderer>();
            properties ??= new MaterialPropertyBlock();
            properties.SetFloat("_FxMode", dashed ? 14 : 0);
            line.SetPropertyBlock(properties);
            line.textureMode = dashed ? LineTextureMode.Tile : LineTextureMode.Stretch;
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.startColor = line.endColor = color;
            line.widthMultiplier = .065f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public void Draw(AimShape shape, Vector3 start, Vector3 end, Vector3 ground, float radius, Material material, Color color,
            System.Func<Vector3, Vector3> projectGround = null, float channelLength = 12f)
        {
            var line = Prepare(material, color, false);
            line.loop = shape != AimShape.Arc;
            Vector3 Surface(Vector3 p) => (projectGround == null ? p : projectGround(p)) + Vector3.up * .055f;
            if (shape == AimShape.Channel)
            {
                var direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
                if (direction == Vector3.zero) direction = Vector3.forward;
                var side = Vector3.Cross(Vector3.up, direction) * 1.25f;
                var a = new Vector3(start.x, ground.y, start.z);
                int steps = Mathf.Max(1, Mathf.CeilToInt(channelLength));
                line.positionCount = 2 * (steps + 1);
                for (int i = 0; i <= steps; i++)
                {
                    var spine = a + direction * (channelLength * i / steps);
                    line.SetPosition(i, Surface(spine - side));
                    line.SetPosition(line.positionCount - 1 - i, Surface(spine + side));
                }
                return;
            }
            const int segments = 48;
            line.positionCount = line.loop ? segments : segments + 1;
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)segments, angle = 2 * Mathf.PI * t;
                line.SetPosition(i, shape == AimShape.Arc ? SpellVisual.FireballPosition(start, end, t)
                    : Surface(ground + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius));
            }
        }
    }
}
