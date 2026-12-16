using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sin.BattleVfx.Chapter2.Editor
{
    // Bake particle initial conditions once. Each emitter uses one static mesh and one draw.
    sealed class FoundryMeshes
    {
        readonly System.Random random = new System.Random(1007);
        readonly List<Vector3> positions = new();
        readonly List<Vector4> cards = new(), motion = new(), timing = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();
        float Range(float a, float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        Vector3 Radial()
        {
            float a = Range(0, 2*Mathf.PI);
            return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        }

        enum Family { Cloud, Ember, Liquid }

        void Quad(Vector3 origin, Vector3 velocity, float gravity, float birth, float life,
            float width, float length, Color color, Family family)
        {
            int start = positions.Count;
            float seed = Range(0,6.28f);
            for (int i=0; i<4; i++)
            {
                positions.Add(origin);
                colors.Add(color);
                cards.Add(new Vector4(i==1 || i==2 ? 1 : 0, i>=2 ? 1 : 0,width,length));
                motion.Add(new Vector4(velocity.x,velocity.y,velocity.z,gravity));
                timing.Add(new Vector4(birth,life,(int)family,seed));
            }
            triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }

        public void Cinders()
        {
            for (int i=0; i<98; i++)
            {
                bool ember = i>=32;
                Vector3 radial = Radial();
                Vector3 p = radial*Range(.15f,2.12f) + Vector3.up*Range(.08f,.36f);
                float radius = ember ? Range(.018f,.038f) : Range(.37f,.76f);
                Quad(p,radial*.18f+Vector3.up*Range(.12f,.46f),0,Range(0,3),Range(1,2.4f),
                    radius,radius*(ember ? 1.5f : .68f),
                    ember ? new Color(3.2f,.49f,.045f,.92f) : new Color(.15f,.12f,.105f,.48f),
                    ember ? Family.Ember : Family.Cloud);
            }
        }

        public void Slam()
        {
            for (int i=0; i<27; i++)
            {
                float r = Range(.38f,.95f);
                Quad(Radial()*Range(0,.49f),Radial()*Range(.2f,1.4f)+Vector3.up*Range(2.5f,5.6f),
                    .7f,Range(0,.35f),Range(.8f,1.65f),r,r*1.13f,new Color(.24f,.15f,.13f,.86f),Family.Cloud);
            }
            for (int i=0; i<150; i++)
            {
                Vector3 dir = Radial();
                bool chunk = i<35;
                float r = chunk ? Range(.065f,.15f) : Range(.014f,.04f);
                Quad(dir*.21f+Vector3.up*.1f,dir*Range(.5f,6.2f)+Vector3.up*Range(1.8f,7f),
                    9.5f,Range(.01f,.17f),Range(.62f,1.4f),r,r*(chunk ? 1.5f : 4.8f),
                    chunk ? new Color(2.4f,.18f,.018f,1) : new Color(5.6f,1.7f,.14f,1),Family.Ember);
            }
        }

        public void Oil()
        {
            for (int i=0; i<105; i++)
            {
                Vector3 dir = Radial();
                float r = Range(.022f,.095f);
                Quad(dir*Range(.08f,.47f)+Vector3.up*.13f,dir*Range(1.4f,5.2f)+Vector3.up*Range(1.4f,4.7f),
                    11,Chapter2Playback.FlaskImpact+Range(0,.09f),1.1f,r,r*Range(1.1f,2.9f),
                    Color.Lerp(new Color(.012f,.008f,.012f), new Color(.085f,.064f,.033f),Range(0,1)),Family.Liquid);
            }
        }

        public void Flood()
        {
            // Parallel jets strike the quench line before steam rises along its full width.
            for (int i=0; i<240; i++)
            {
                float r = Range(.035f,.12f);
                Quad(new Vector3(Range(-2.35f,2.35f),Range(.58f,1.3f),-2.8f),
                    new Vector3(Range(-.3f,.3f),Range(.3f,1.7f),Range(6.7f,8.5f)),5,
                    Range(0,.78f),.88f,r,Range(.32f,.78f),new Color(.13f,.39f,.53f,.54f),Family.Liquid);
            }
            for (int i=0; i<85; i++)
            {
                float r = Range(.42f,1.1f);
                Quad(new Vector3(Range(-2.45f,2.45f),.12f,Range(.55f,1.65f)),
                    new Vector3(Range(-.64f,.64f),Range(1.55f,4.4f),Range(.1f,.75f)),.65f,
                    Range(.46f,.91f),Range(.9f,1.7f),r,r*1.18f,new Color(.83f,.88f,.94f,.69f),Family.Cloud);
            }
        }

        public void Bake(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0,cards);
            mesh.SetUVs(1,motion);
            mesh.SetUVs(2,timing);
            mesh.SetTriangles(triangles,0);
            mesh.bounds = new Bounds(Vector3.up*2, new Vector3(20,16,20));
        }

        public static void Flask(Mesh mesh)
        {
            // Turned stoneware belly, shoulder, neck and raised lip, in metres.
            Vector2[] profile = { new(0,-.23f),new(.15f,-.23f),new(.21f,-.17f),new(.235f,-.03f),
                new(.205f,.085f),new(.09f,.17f),new(.064f,.22f),new(.065f,.28f),
                new(.085f,.285f),new(.085f,.32f),new(.055f,.32f),new(.052f,.36f),new(0,.36f) };
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            const int sides=24;
            for (int j=0; j<profile.Length; j++)
                for (int i=0; i<sides; i++)
                {
                    float a = 2*Mathf.PI*i/sides;
                    vertices.Add(new Vector3(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x));
                    if (j==0) continue;
                    int lo=(j-1)*sides+i, next=(j-1)*sides+(i+1)%sides;
                    indices.AddRange(new[]{lo,lo+sides,next+sides,lo,next+sides,next});
                }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
        }
    }
}
