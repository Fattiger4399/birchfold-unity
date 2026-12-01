using UnityEngine;

namespace Birchfold
{
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class BirchfoldTacticalCamera : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Terrain terrain;
        [SerializeField] InvestigationHUD hud;
        [SerializeField, Min(0)] float vistaInsetMetres = 48f;
        BirchfoldGeneratedWorld world;

        const float MinHeight = 10f, OpeningHeight = 24f, MaxHeight = 38f, AimHeight = 1f;
        Vector3 focus, target, focusVelocity;
        float height = OpeningHeight, targetHeight = OpeningHeight, zoomVelocity, yaw = 35f;
        bool following = true, initialized;

        public void Configure(Transform player, Terrain terrain, InvestigationHUD hud)
        {
            this.player = player;
            this.terrain = terrain;
            this.hud = hud;
            initialized = false;
        }

        void LateUpdate()
        {
            if (!player || !terrain || !terrain.terrainData) return;
            if (!initialized)
            {
                world = GetComponentInParent<BirchfoldGeneratedWorld>();
                focus = target = WithinTerrain(player.position + AimHeight * Vector3.up);
                initialized = following = true;
                focusVelocity = Vector3.zero;
            }

            float dt = Time.deltaTime;
            if (!hud || !hud.IsOpen)
            {
                if (!hud || !hud.BlocksWorldInput(Input.mousePosition))
                {
                    targetHeight = Mathf.Clamp(targetHeight - Input.mouseScrollDelta.y * 2.5f, MinHeight, MaxHeight);
                    if (Input.GetMouseButton(2)) yaw += 3f * Input.GetAxisRaw("Mouse X");
                }
                yaw += Axis(KeyCode.E, KeyCode.Q) * 85f * dt;
                Vector3 pan = Vector3.ClampMagnitude(new Vector3(Axis(KeyCode.D, KeyCode.A), 0, Axis(KeyCode.W, KeyCode.S)), 1f);
                if (pan.sqrMagnitude > 0)
                {
                    following = false;
                    target += Quaternion.Euler(0, yaw, 0) * pan * ((10f + 1.1f * height) * dt);
                }
                if (Input.GetKeyDown(KeyCode.Home) || Input.GetKeyDown(KeyCode.Space)) following = true;
            }

            if (following) target = player.position + AimHeight * Vector3.up;
            target = WithinTerrain(target);
            float ground = Ground(target) + AimHeight;
            target.y = following ? Mathf.Max(ground, target.y) : ground;
            focus = WithinTerrain(Vector3.SmoothDamp(focus, target, ref focusVelocity, .09f, Mathf.Infinity, dt));
            focus.y = Mathf.Max(focus.y, Ground(focus) + .8f);
            height = Mathf.SmoothDamp(height, targetHeight, ref zoomVelocity, .16f, Mathf.Infinity, dt);
            Vector3 eye = WithinTerrain(focus + EyeOffset(height, yaw));
            // Lift the sightline as well as the eye: a ridge can stand between two clear endpoints.
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                Vector3 sight = Vector3.Lerp(focus, eye, t);
                eye.y += Mathf.Max(0, Ground(sight) + .8f - sight.y) / t;
            }
            transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
        }

        static Vector3 EyeOffset(float height, float yaw)
        {
            float rise = height - AimHeight;
            float pitch = Mathf.Lerp(32f, 45f, Mathf.InverseLerp(MinHeight, OpeningHeight, height));
            float back = rise / Mathf.Tan(pitch * Mathf.Deg2Rad);
            return new Vector3(-back * Mathf.Sin(yaw * Mathf.Deg2Rad), rise, -back * Mathf.Cos(yaw * Mathf.Deg2Rad));
        }

        float Ground(Vector3 p) => terrain.GetPosition().y + terrain.SampleHeight(p);

        Vector3 WithinTerrain(Vector3 p)
        {
            return ClampXZ(p, terrain.GetPosition(), terrain.terrainData.size, world && world.seamlessInteriorsInstalled ? vistaInsetMetres : 0f);
        }

        public static Vector3 ClampXZ(Vector3 p, Vector3 origin, Vector3 size, float inset)
        {
            float dx = Mathf.Clamp(inset, 0, size.x * .5f), dz = Mathf.Clamp(inset, 0, size.z * .5f);
            p.x = Mathf.Clamp(p.x, origin.x + dx, origin.x + size.x - dx);
            p.z = Mathf.Clamp(p.z, origin.z + dz, origin.z + size.z - dz);
            return p;
        }

        static int Axis(KeyCode positive, KeyCode negative) => (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);
    }
}
