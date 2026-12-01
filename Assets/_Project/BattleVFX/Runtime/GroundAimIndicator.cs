using UnityEngine;
using UnityEngine.Rendering;

namespace Sin.BattleVfx
{
    public enum AimShape { Circle, Channel, Arc }

    [RequireComponent(typeof(LineRenderer))]
    public sealed class GroundAimIndicator : MonoBehaviour
    {
        public void Draw(AimShape shape, Vector3 start, Vector3 end, Vector3 ground, float radius, Material material, Color color)
        {
            var line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.startColor = line.endColor = color;
            line.widthMultiplier = .065f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.loop = shape != AimShape.Arc;
            ground.y += .035f;
            if (shape == AimShape.Channel)
            {
                var direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
                if (direction == Vector3.zero) direction = Vector3.forward;
                var side = Vector3.Cross(Vector3.up, direction) * 1.25f;
                var a = new Vector3(start.x, ground.y, start.z);
                var b = a + direction * 12f;
                line.positionCount = 4;
                line.SetPositions(new[] { a - side, a + side, b + side, b - side });
                return;
            }
            const int segments = 48;
            line.positionCount = line.loop ? segments : segments + 1;
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)segments, angle = 2 * Mathf.PI * t;
                line.SetPosition(i, shape == AimShape.Arc ? SpellVisual.FireballPosition(start, end, t)
                    : ground + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
            }
        }
    }
}
