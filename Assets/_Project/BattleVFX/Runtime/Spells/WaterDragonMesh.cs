using System.Collections.Generic;
using UnityEngine;

namespace Sin.BattleVfx
{
    internal static class WaterDragonMesh
    {
        internal const float Length = 12f, Width = 2.5f;
        // Each station contains a local center and radius; the nose is at z=0 and the tail at z=-12.
        static readonly Vector4[] spine = {
            new Vector4(0,.02f,-Length,.003f), new Vector4(-.46f,.3f,-10.4f,.085f),
            new Vector4(-.21f,.61f,-8.5f,.32f), new Vector4(.49f,.36f,-6.6f,.65f),
            new Vector4(.25f,.14f,-4.8f,.74f), new Vector4(-.23f,.46f,-3.2f,.58f),
            new Vector4(0,.26f,-1.68f,.46f), new Vector4(0,.18f,-1.2f,.51f),
            new Vector4(0,.24f,-.86f,.59f), new Vector4(0,.18f,-.60f,.40f),
            new Vector4(0,.16f,-.22f,.34f), new Vector4(0,.11f,-.04f,.24f), new Vector4(0,.10f,0,.008f)
        };

        internal static Mesh Build()
        {
            const int sides = 12;
            var verts = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>();
            // z-aligned sections keep the nose and the exit plane at their exact gameplay positions.
            void Loft(Vector4[] path, float height, float foam, bool axial = false)
            {
                int first = verts.Count;
                for (int j = 0; j < path.Length; j++)
                {
                    Vector3 center = path[j];
                    Vector3 tangent = ((Vector3)(path[Mathf.Min(j + 1, path.Length - 1)] - path[Mathf.Max(j - 1, 0)])).normalized;
                    Vector3 right = axial ? Vector3.right : Vector3.Cross(Vector3.up, tangent).normalized;
                    Vector3 up = axial ? Vector3.up : Vector3.Cross(tangent, right);
                    for (int i = 0; i < sides; i++)
                    {
                        float a = 2f * Mathf.PI * i / sides;
                        verts.Add(center + path[j].w * (Mathf.Cos(a) * right + height * Mathf.Sin(a) * up));
                        colors.Add(new Color(foam, 0, 0, 1));
                        if (j == path.Length - 1) continue;
                        int v = first + j * sides + i, w = first + j * sides + (i + 1) % sides;
                        tris.Add(v); tris.Add(w); tris.Add(v + sides);
                        tris.Add(w); tris.Add(w + sides); tris.Add(v + sides);
                    }
                }
            }

            const int smoothSpans = 6, steps = 6;
            var body = new List<Vector4>();
            for (int i = 0; i < smoothSpans; i++)
                for (int j = 0; j < steps; j++)
                {
                    float t = j / (float)steps;
                    Vector4 a = spine[Mathf.Max(i - 1, 0)], b = spine[i], c = spine[i + 1], d = spine[i + 2];
                    body.Add(.5f * (2*b + (-a+c)*t + (2*a-5*b+4*c-d)*(t*t) + (-a+3*b-3*c+d)*(t*t*t)));
                }
            for (int i = smoothSpans; i < spine.Length; i++) body.Add(spine[i]);
            Loft(body.ToArray(), .76f, 0, true);
            // Separate lower jaw leaves a real opening below the beak, even when unlit or viewed side-on.
            Loft(new[] { new Vector4(0,.04f,-1.27f,.32f), new Vector4(0,-.12f,-.88f,.44f),
                new Vector4(0,-.27f,-.49f,.31f), new Vector4(0,-.24f,-.13f,.21f), new Vector4(0,-.22f,-.075f,.006f) }, .39f, .30f, true);
            foreach (int s in new[] { -1, 1 })
            {
                Loft(new[] { new Vector4(s*.4f,.46f,-1.03f,.19f), new Vector4(s*.59f,.70f,-1.22f,.15f),
                    new Vector4(s*.74f,.99f,-1.61f,.080f), new Vector4(s*.82f,1.28f,-1.95f,.008f) }, .92f, .65f);
                Loft(new[] { new Vector4(s*.61f,.73f,-1.26f,.092f), new Vector4(s*.64f,.97f,-1.26f,.055f),
                    new Vector4(s*.63f,1.13f,-1.34f,.005f) }, .85f, .78f);
                Loft(new[] { new Vector4(s*.20f,.12f,-.17f,.052f), new Vector4(s*.56f,.03f,-.32f,.062f),
                    new Vector4(s*.94f,-.13f,-.77f,.053f), new Vector4(s*1.19f,.01f,-1.46f,.03f),
                    new Vector4(s*1.245f,.30f,-2.12f,.005f) }, .8f, .75f);
                Loft(new[] { new Vector4(s*.43f,.43f,-1.12f,.015f), new Vector4(s*.51f,.43f,-.95f,.115f),
                    new Vector4(s*.48f,.39f,-.81f,.082f), new Vector4(s*.42f,.35f,-.75f,.008f) }, .82f, 1f, true);
            }
            // Metres from tail to snout, then a continuous transverse projection (no wrapped ring seam).
            var uv = new List<Vector2>(verts.Count);
            foreach (var p in verts) uv.Add(new Vector2(p.z + Length, p.x * .8f + p.y * .6f));
            var mesh = new Mesh { name = "Water dragon: spline, jaws, eyes, antlers and barbels" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetColors(colors); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals();
            var bounds = mesh.bounds;
            Debug.Assert(Mathf.Abs(bounds.size.z - Length) < .02f && Mathf.Abs(bounds.size.x - Width) < .03f,
                "Water dragon mesh must occupy a 12m x 2.5m strike corridor.");
            bounds.Expand(.55f); // Body wave and normal-directed surface displacement.
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
