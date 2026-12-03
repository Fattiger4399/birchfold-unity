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

        bool combat, autoFocus;
        bool previousFollowing;
        float previousHeight;
        Vector3 previousTarget;
        public void SetCombatMode(bool active)
        {
            if (combat == active) return;
            bool ready = Initialize();
            combat = active;
            if (active)
            {
                previousFollowing = following; previousTarget = target; previousHeight = targetHeight;
                following = false; targetHeight = height;
                if (ready)
                {
                    // F9 warps the player before combat: render deployment here, not at the old exploration focus.
                    focus = target = ClampFocus(player.position + AimHeight * Vector3.up);
                    focus.y = Mathf.Max(focus.y, Ground(focus) + AimHeight);
                    PlaceEye();
                }
            }
            else { following = previousFollowing; target = previousTarget; targetHeight = previousHeight; }
            autoFocus = false; focusVelocity = Vector3.zero; zoomVelocity = 0;
        }

        public void RequestAutoFocus(Vector3 worldPos, bool punchZoom)
        {
            if (!combat) return;
            var p = GetComponent<Camera>().WorldToViewportPoint(worldPos + Vector3.up);
            if (p.z > 0 && p.x > .18f && p.x < .82f && p.y > .27f && p.y < .78f) return;
            target = worldPos + Vector3.up; following = false; autoFocus = true;
            if (punchZoom) targetHeight = Mathf.Min(targetHeight, Mathf.Max(MinHeight, previousHeight - 3f));
        }

        public void Configure(Transform player, Terrain terrain, InvestigationHUD hud)
        {
            this.player = player;
            this.terrain = terrain;
            this.hud = hud;
            initialized = false;
        }

        bool Initialize()
        {
            if (!player || !terrain || !terrain.terrainData) return false;
            if (!initialized)
            {
                world = GetComponentInParent<BirchfoldGeneratedWorld>();
                focus = target = ClampFocus(player.position + AimHeight * Vector3.up);
                following = !combat; focusVelocity = Vector3.zero;
                initialized = true;
            }
            return true;
        }

        static readonly System.Func<KeyCode,bool> KeyHeld = Input.GetKey;
        void LateUpdate()
        {
            bool middle = Input.GetMouseButton(2);
            StepCamera(Time.deltaTime, Time.unscaledDeltaTime, KeyHeld, middle, middle ? Input.GetAxisRaw("Mouse X") : 0,
                Input.mouseScrollDelta.y, Input.GetKeyDown(KeyCode.Home) || Input.GetKeyDown(KeyCode.Space));
        }

        void StepCamera(float scaledDt, float unscaledDt, System.Func<KeyCode,bool> held, bool middle, float drag, float scroll, bool recenter)
        {
            if (!Initialize()) return;
            float dt = combat ? unscaledDt : scaledDt;
            bool keys = !hud || !hud.IsOpen, pointer = keys && (!hud || !hud.BlocksWorldInput(Input.mousePosition));
            bool manual = middle || scroll != 0;
            var pan = new Vector3(Axis(KeyCode.D, KeyCode.A, held, ref manual), 0, Axis(KeyCode.W, KeyCode.S, held, ref manual));
            float turn = Axis(KeyCode.E, KeyCode.Q, held, ref manual);
            if (combat && manual && (autoFocus || following))
            {
                autoFocus = following = false; target = focus; targetHeight = height; focusVelocity = Vector3.zero; zoomVelocity = 0;
            }
            if (pointer)
            {
                targetHeight = Mathf.Clamp(targetHeight - scroll * 2.5f, MinHeight, MaxHeight);
                if (middle) yaw += 3f * drag;
            }
            if (keys) yaw += turn * 85f * dt;
            if (keys && pan.sqrMagnitude > 0)
            {
                following = false;
                target += Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(pan, 1f) * ((10f + 1.1f * height) * dt);
            }
            if (!combat && keys && recenter) following = true;
            if (following) target = player.position + AimHeight * Vector3.up;
            target = ClampFocus(target);
            float ground = Ground(target) + AimHeight;
            target.y = following ? Mathf.Max(ground, target.y) : ground;
            focus = ClampFocus(Vector3.SmoothDamp(focus, target, ref focusVelocity, .09f, Mathf.Infinity, dt));
            focus.y = Mathf.Max(focus.y, Ground(focus) + .8f);
            height = Mathf.SmoothDamp(height, targetHeight, ref zoomVelocity, .16f, Mathf.Infinity, dt);
            PlaceEye();
        }

        void PlaceEye()
        {
            Vector3 eye = focus + EyeOffset(height, yaw);
            if (!combat) eye = WithinTerrain(eye);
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

        Vector3 ClampFocus(Vector3 p)
        {
            if (!combat) return WithinTerrain(p);
            // The entire playable terrain plus 15 m on every edge covers both teams, including subsequent moves.
            var margin = new Vector3(15f, 0, 15f);
            return ClampXZ(p, terrain.GetPosition() - margin, terrain.terrainData.size + 2f * margin, 0);
        }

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

        static int Axis(KeyCode positive, KeyCode negative, System.Func<KeyCode,bool> held, ref bool manual)
        {
            bool pos = held(positive), neg = held(negative);
            manual |= pos || neg;
            return (pos ? 1 : 0) - (neg ? 1 : 0);
        }
    }
}
