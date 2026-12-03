using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Mote = Sin.BattleVfx.SpellParticles.Kind;

namespace Sin.BattleVfx
{
    public enum SpellKind { Fireball, WaterDragon, ChainLightning, PurpleDetonation, Strike, PurpleToss, CorrosiveLash, DetonationWave }

    public sealed class SpellVisual : MonoBehaviour
    {
        public SpellKind kind;
        public Material effectMaterial, waterMaterial;
        public bool Completed { get; internal set; }

        [SerializeField, Min(.005f)] float lightningResampleSeconds = .04f, lightningHopSeconds = .08f;
        static Color Glow(Color hue, float white, float exposure, float alpha = 1f)
        {
            Color c = Color.Lerp(hue, Color.white, white) * exposure;
            c.a = alpha;
            return c;
        }
        static readonly int VisibleLength = Shader.PropertyToID("_VisibleLength"), Fade = Shader.PropertyToID("_Fade");
        Mesh dragon;

        public static Vector3 FireballPosition(Vector3 start, Vector3 end, float t) =>
            Vector3.Lerp(start, end, t) + Vector3.up * (4f * t * (1f - t) * 2.2f);

        public IEnumerator Travel(Vector3 start, Vector3[] points, SkillPresentationSO skill, Action<int> impact, SpellKind? variant = null, float? channelLength = null)
        {
            if (!skill || points == null || points.Length == 0) yield break;
            var style = variant ?? kind;
            switch (style)
            {
                case SpellKind.Strike: yield return Strike(start, points[0], impact); break;
                case SpellKind.Fireball: case SpellKind.PurpleDetonation: case SpellKind.PurpleToss: case SpellKind.CorrosiveLash:
                    yield return Projectile(start, points[0], skill, impact, style); break;
                case SpellKind.WaterDragon: yield return Water(start, points, skill, impact, channelLength); break;
                case SpellKind.ChainLightning: yield return Lightning(start, points, skill, impact); break;
            }
        }

        static void Paint(Renderer renderer, Color linearHDR, int mode)
        {
            // LineRenderer bakes its gradient to Color32. Carry HDR in an MPB, only fade with vertex alpha.
            var properties = new MaterialPropertyBlock();
            properties.SetVector("_FxTint", (Vector4)linearHDR);
            properties.SetFloat("_FxMode", mode);
            renderer.SetPropertyBlock(properties);
        }

        LineRenderer Line(string label, Color color, float width, int mode = 0)
        {
            var go = new GameObject(label) { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = effectMaterial;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = Color.white;
            Paint(line, color, mode);
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        IEnumerator Strike(Vector3 start, Vector3 end, Action<int> impact)
        {
            var slash = Line("Strike", new Color(2,1.8f,1.4f), .085f);
            slash.positionCount = 3;
            var windup = Vector3.Lerp(start, end, .6f) + Vector3.up * .55f;
            slash.SetPosition(0, windup);
            for (float t = 0; t < 1; t += Time.deltaTime / .1f)
            {
                slash.SetPosition(1, Vector3.Lerp(windup, end, t * .55f));
                slash.SetPosition(2, Vector3.Lerp(windup, end, t));
                yield return null;
            }
            slash.SetPosition(2,end);
            impact?.Invoke(0);
            yield return new WaitForSeconds(.045f);
        }

        IEnumerator Projectile(Vector3 start, Vector3 end, SkillPresentationSO skill, Action<int> impact, SpellKind style)
        {
            bool fire = style == SpellKind.Fireball;
            Color hue = skill.lightColor / Mathf.Max(.001f,skill.lightColor.maxColorComponent);
            Color edge = Glow(hue,0,fire ? 3.8f : 5f);
            Color hot = fire ? new Color(5.5f,4.65f,2.1f) : edge;
            var tail = Line("Turbulent wake", edge, fire ? .65f : .36f, 2);
            tail.startWidth = .018f;
            tail.startColor = new Color(1,1,1,0);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = fire ? "Molten fireball" : "Void seed";
            orb.transform.SetParent(transform,false);
            orb.layer = gameObject.layer;
            var collider = orb.GetComponent<Collider>();
            collider.enabled = false; Destroy(collider);
            var head = orb.GetComponent<MeshRenderer>();
            head.sharedMaterial = effectMaterial; head.shadowCastingMode = ShadowCastingMode.Off; head.receiveShadows = false;
            head.localBounds = new Bounds(Vector3.zero,Vector3.one*1.5f);
            orb.transform.localScale = Vector3.one * (fire ? .88f : .62f);
            Paint(head,edge,fire ? 1 : 13);
            const int knots = 14;
            var wake = new Vector3[knots];
            tail.positionCount = knots;
            Vector3 Path(float t) => fire || style == SpellKind.PurpleToss ? FireballPosition(start, end, t) : Vector3.Lerp(start, end, t);
            float duration = Mathf.Max(.001f, skill.travelSeconds), since = Time.time, nextMote = 0;
            while (true)
            {
                float t = Mathf.Clamp01((Time.time - since) / duration), p = skill.TravelProgress(t);
                float rear = skill.TravelProgress(Mathf.Max(0, t - .21f));
                for (int j = 0; j < knots; j++) wake[j] = Path(Mathf.Lerp(rear, p, j / (knots - 1f)));
                tail.SetPositions(wake);
                Vector3 nose = wake[knots - 1], axis = (Path(Mathf.Min(1, p + .004f)) - Path(Mathf.Max(0, p - .004f))).normalized;
                orb.transform.SetPositionAndRotation(nose, Quaternion.Euler(t*141,t*283,t*57));
                for (; nextMote <= p; nextMote += .035f)
                {
                    var at = Path(nextMote);
                    SpellParticles.Scatter(at,-axis + Vector3.up*.4f,edge,2,effectMaterial,1.2f,fire ? .19f : .054f,.29f,
                        growth: -.42f,stretch: fire ? 1.65f : 1.25f,kind: fire ? Mote.Flame : Mote.Ash);
                    if (fire) SpellParticles.Scatter(at-Vector3.up*.12f,-axis*.7f+Vector3.up,new Color(.065f,.052f,.045f,.65f),1,
                        effectMaterial,.68f,.205f,.55f,growth: 1.08f,kind: Mote.Smoke);
                }
                if (t >= 1) break;
                yield return null;
            }
            tail.enabled = head.enabled = false;
            if (fire)
            {
                SpellParticles.Scatter(end+Vector3.up*.17f, Vector3.up,new Color(.049f,.041f,.043f,.89f),23,effectMaterial,
                    1.15f,.38f,1.56f,growth: 1.65f,spread: 1.45f,kind: Mote.Smoke);
                SpellParticles.Scatter(end,Vector3.up,edge,27,effectMaterial,2.55f,.23f,.46f,3.8f,-.44f,1.8f,1.45f,Mote.Flame);
                SpellParticles.Scatter(end+Vector3.up*.07f,Vector3.up,Glow(hue,.45f,5.1f),48,effectMaterial,
                    4.85f,.025f,1.4f,18f,-.33f,5.4f,1.32f,Mote.Spark,2);
                SpellParticles.Scatter(end+Vector3.up*.16f,Vector3.up,hot,1,effectMaterial,0,1.03f,.15f,growth: -.96f,kind: Mote.Flash);
                impact?.Invoke(0);
                yield break;
            }
            if (style == SpellKind.PurpleToss || style == SpellKind.CorrosiveLash)
            {
                SpellParticles.Scatter(end, Vector3.up, edge, 18, effectMaterial, 1.6f, .08f, .54f, 3f, kind:Mote.Drop);
                impact?.Invoke(0);
                yield break;
            }
            float delay = Mathf.Max(0, skill.aftermathDelay);
            var corePoint = end + Vector3.up*.33f;
            SpellParticles.Scatter(corePoint,Vector3.up,edge,1,effectMaterial,0,1.04f,Mathf.Max(.01f,delay),growth:-.64f,kind:Mote.Void);
            SpellParticles.Scatter(end+Vector3.up*.035f,Vector3.up,edge,1,effectMaterial,0,1.7f,.5f,kind:Mote.Cracks);
            impact?.Invoke(0);
            var ring = Line("Violet pressure front",edge,.087f);
            ring.loop = true; ring.positionCount = 40;
            float firstHit = Time.unscaledTime;
            while (Time.unscaledTime - firstHit < delay)
            {
                Ring(ring, end, Mathf.Lerp(1.1f, .13f, (Time.unscaledTime - firstHit) / delay));
                yield return null;
            }
            ring.enabled = false;
            impact?.Invoke(0);
            yield return Detonate(end, skill);
        }

        public IEnumerator Detonate(Vector3 end, SkillPresentationSO skill)
        {
            var edge = Glow(skill.lightColor / Mathf.Max(.001f, skill.lightColor.maxColorComponent), 0, 5f);
            var corePoint = end + Vector3.up * .33f;
            var ring = Line("Detonation wave", edge, .087f);
            ring.loop = true; ring.positionCount = 40;
            for (int j=0;j<9;j++)
            {
                float a=j*Mathf.PI*2/9;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                SpellParticles.Scatter(end+Vector3.up*.17f+radial*.53f,radial,new Color(.051f,.017f,.071f,.94f),3,effectMaterial,
                    1.7f,.46f,1.62f,growth:1.6f,stretch:.51f,spread:.54f,kind:Mote.Miasma);
            }
            SpellParticles.Scatter(end,Vector3.up,new Color(.15f,.067f,.19f,.94f),28,effectMaterial,.78f,.046f,1.8f,.29f,.2f,1.3f,1.7f,Mote.Ash);
            SpellParticles.Scatter(end+Vector3.up*.046f,Vector3.up,edge,1,effectMaterial,0,2.27f,.56f,kind:Mote.Cracks);
            SpellParticles.Scatter(corePoint,Vector3.up,edge,1,effectMaterial,0,1.24f,.36f,growth:-.59f,kind:Mote.Void);
            float secondHit = Time.time;
            while (Time.time - secondHit < .38f)
            {
                float t = (Time.time - secondHit) / .38f;
                Ring(ring, end, Mathf.Lerp(.13f, 2.12f, 1f - (1f-t)*(1f-t)));
                ring.startColor = ring.endColor = new Color(1,1,1,(1f-t)*(1f-t));
                yield return null;
            }
        }

        static void Ring(LineRenderer ring, Vector3 center, float radius)
        {
            int count = ring.positionCount;
            for (int i = 0; i < count; i++)
            {
                float a = i * (2f * Mathf.PI / count);
                ring.SetPosition(i, center + Vector3.up * .08f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius);
            }
        }

        IEnumerator Water(Vector3 start, Vector3[] points, SkillPresentationSO skill, Action<int> impact, float? channelLength)
        {
            float reach = Mathf.Clamp(channelLength ?? WaterDragonMesh.Length, 0, WaterDragonMesh.Length);
            Color mist = Glow(skill.lightColor,.53f,1.24f,.42f), spray = Glow(skill.lightColor,.73f,3.65f,.86f);
            Vector3 axis = (points[0] - start).normalized;
            if (axis == Vector3.zero) axis = Vector3.forward;
            var rotation = Quaternion.LookRotation(axis, Mathf.Abs(axis.y) > .99f ? Vector3.forward : Vector3.up);
            var owner = GetComponentInParent<BattleVfxPlayer>();
            int groundMask = owner ? (int)owner.groundMask : Physics.DefaultRaycastLayers;
            Vector3 side = rotation * Vector3.right;
            var gates = new float[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 delta = points[i] - start;
                float d = Vector3.Dot(delta, axis), radius = WaterDragonMesh.Width * .5f;
                // Combat passes the engine's footprint hits (including each target's collision radius).
                gates[i] = channelLength.HasValue || d >= -.001f && d <= reach + .001f && (delta - axis * d).sqrMagnitude <= radius * radius
                    ? Mathf.Clamp(d, 0, reach) : float.PositiveInfinity;
            }
            if (!dragon) dragon = WaterDragonMesh.Build();
            var block = new MaterialPropertyBlock();
            var draw = new RenderParams(waterMaterial) { matProps = block, shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false, worldBounds = new Bounds(start + axis * 6f, Vector3.one * 16f), layer = gameObject.layer };
            float began = Time.time, duration = Mathf.Max(.001f, skill.travelSeconds), nextSplash = .6f;
            while (true)
            {
                float age = Time.time - began, t = Mathf.Clamp01(age / duration);
                float length = skill.TravelProgress(t) * reach;
                Vector3 nose = start + axis * length;
                float fade = 1f - Mathf.Clamp01((age - duration) / .46f);
                block.SetFloat(VisibleLength, length); block.SetFloat(Fade, fade);
                if (waterMaterial) Graphics.RenderMesh(draw, dragon, 0, Matrix4x4.TRS(nose, rotation, Vector3.one));
                for (; nextSplash <= length; nextSplash += .47f)
                    for (int flank=-1;flank<=1;flank+=2)
                    {
                        Vector3 outwards = side * flank;
                        Vector3 bank = start + axis * nextSplash + outwards * .74f;
                        if (Physics.Raycast(bank+Vector3.up*.2f,Vector3.down,out var ground,2.5f,groundMask,QueryTriggerInteraction.Ignore))
                            bank=ground.point+ground.normal*.12f;
                        Vector3 jet = (outwards + Vector3.up*.42f - axis*.35f).normalized;
                        SpellParticles.Scatter(bank,jet,mist,2,effectMaterial,2.4f,.135f,.43f,growth:1.6f,stretch:.64f,kind:Mote.Mist);
                        SpellParticles.Scatter(bank,jet,spray,3,effectMaterial,3.8f,.034f,.36f,7.8f,-.5f,4.3f,.47f,Mote.Spark);
                        SpellParticles.Scatter(bank,jet,spray,2,effectMaterial,2.8f,.048f,.54f,8f,-.32f,1.65f,.7f,Mote.Drop);
                    }
                for (int i = 0; i < gates.Length; i++)
                    if (length >= gates[i])
                    {
                        gates[i] = float.PositiveInfinity;
                        SpellParticles.Scatter(points[i],Vector3.up+axis*.5f,mist,19,effectMaterial,2.3f,.18f,.68f,growth:1.8f,kind:Mote.Mist);
                        SpellParticles.Scatter(points[i],Vector3.up,spray,38,effectMaterial,3.9f,.047f,.61f,9f,-.44f,2.3f,1.2f,Mote.Drop);
                        impact?.Invoke(i);
                    }
                if (fade <= 0) break;
                yield return null;
            }
        }

        IEnumerator Lightning(Vector3 start, Vector3[] points, SkillPresentationSO skill, Action<int> impact)
        {
            const float afterglow = .14f;
            float retick = Mathf.Max(.005f, lightningResampleSeconds), hop = Mathf.Max(.005f, lightningHopSeconds);
            Color spray = Glow(skill.lightColor,.55f,4.7f);
            const int steps = 12;
            var halo = Line("Ionised air",new Color(.18f,2.2f,3.55f,.32f),.18f);
            var core = Line("Arc",new Color(6,6,6,1),.04f);
            core.sortingOrder = 1;
            var forks = new[] { Line("Leader A",spray,.024f), Line("Leader B",spray,.018f) };
            var path = new Vector3[1 + steps * points.Length];
            path[0] = start;
            var random = new System.Random(463);
            float first = Mathf.Max(.001f, skill.travelSeconds), last = first + (points.Length - 1) * hop;
            float began = Time.unscaledTime;
            int previousTick = -1, hits = 0;
            while (true)
            {
                float elapsed = Time.unscaledTime - began;
                int tick = Mathf.FloorToInt(elapsed / retick);
                bool retarget = tick != previousTick;
                if (retarget)
                {
                    previousTick = tick;
                    for (int i = 0; i < points.Length; i++)
                    {
                        Vector3 a = i == 0 ? start : points[i-1], b = points[i], delta = b - a;
                        Vector3 direction = delta.normalized;
                        Vector3 side = Vector3.Cross(Mathf.Abs(direction.y) > .99f ? Vector3.forward : Vector3.up, direction).normalized;
                        Vector3 up = Vector3.Cross(direction, side);
                        for (int j = 1; j < steps; j++)
                        {
                            float t = j / (float)steps, spread = Mathf.Min(.54f, delta.magnitude * .14f) * Mathf.Sin(t * Mathf.PI);
                            path[i*steps+j] = Vector3.Lerp(a,b,t) + (side * ((float)random.NextDouble()*2-1) +
                                up * ((float)random.NextDouble()*2-1)) * spread;
                        }
                        path[(i+1)*steps] = b;
                    }
                }
                float hops = Mathf.Max(0, (elapsed - first) / hop);
                int whole = Mathf.FloorToInt(hops);
                float links = elapsed < first ? skill.TravelProgress(elapsed / first) :
                    Mathf.Min(points.Length, 1f + whole + skill.TravelProgress(hops - whole));
                float index = Mathf.Clamp(links * steps, 0, path.Length-1);
                int n = Mathf.FloorToInt(index), tip = Mathf.Min(n+1, path.Length-1);
                halo.positionCount = core.positionCount = tip + 1;
                for (int j = 0; j <= n; j++) { halo.SetPosition(j,path[j]); core.SetPosition(j,path[j]); }
                if (tip > n)
                {
                    Vector3 head = Vector3.Lerp(path[n], path[tip], index - n);
                    halo.SetPosition(tip,head); core.SetPosition(tip,head);
                }
                float alpha = 1f - Mathf.Clamp01((elapsed-last)/afterglow);
                var white = new Color(1,1,1,alpha);
                halo.startColor = halo.endColor = core.startColor = core.endColor = white;
                for (int j=0;j<forks.Length;j++)
                {
                    var fork = forks[j];
                    fork.startColor = white; fork.endColor = new Color(1,1,1,alpha*.09f);
                    if (!retarget) continue;
                    fork.enabled = n>=2 && (j==0 || random.Next(2)==0);
                    if (!fork.enabled) continue;
                    int root=random.Next(Mathf.Max(1,n-steps),n);
                    Vector3 rootPoint=path[root], along=(path[root]-path[root-1]).normalized;
                    Vector3 lateral=Vector3.Cross(Mathf.Abs(along.y)>.96f ? Vector3.forward : Vector3.up,along).normalized;
                    Vector3 forkEnd=rootPoint + along*.79f + lateral*((j==0 ? 1 : -1) * (.64f+(float)random.NextDouble())) + Vector3.up*.26f;
                    fork.positionCount=5;
                    for (int k=0;k<5;k++)
                    {
                        float t=k*.25f, jitter=k==0||k==4 ? 0 : ((float)random.NextDouble()-.5f)*.43f;
                        fork.SetPosition(k,Vector3.Lerp(rootPoint,forkEnd,t)+lateral*jitter);
                    }
                }
                while (hits < points.Length && elapsed >= first + hits * hop)
                {
                    SpellParticles.Scatter(points[hits],Vector3.up,spray,19,effectMaterial,6.8f,.029f,.24f,3.1f,-.52f,6.8f,1.85f,Mote.Spark);
                    impact?.Invoke(hits);
                    hits++;
                }
                if (alpha <= 0) break;
                yield return null;
            }
        }

        void OnDestroy() { if (dragon) Destroy(dragon); }
    }
}
