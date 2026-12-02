using System.Collections.Generic;
using UnityEngine;

// Local proxy for narrow bank grass: jointed stems, folded tapering leaves and loose oat-like seed panicles.
internal static class EastStreamScatterReed
{
    internal const string File = "FineBankReeds.prefab";
    internal static GameObject Build() {
        var previous=EastStreamScatterAssets.Owned<GameObject>(File); if (previous) return previous;
        var v=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>(); var normals=new List<Vector3>();
        Vector3 Rad(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
        int Add(Vector3 p,Vector3 n,float u,float t) { int i=v.Count; v.Add(p); normals.Add(n.normalized); uv.Add(new Vector2(u,t)); return i; }
        void Strip(int a,int b,int c,int d) { triangles.Add(a);triangles.Add(b);triangles.Add(c); triangles.Add(c);triangles.Add(b);triangles.Add(d); }
        void Stem(Vector3 a,Vector3 b,float radius,float taper) {
            var axis=(b-a).normalized; var u=Vector3.Cross(axis,Vector3.right).normalized; var w=Vector3.Cross(axis,u);
            int first=v.Count;
            for(int k=0;k<2;k++) for(int j=0;j<5;j++) { float p=j*1.256637f;var n=u*Mathf.Cos(p)+w*Mathf.Sin(p); Add((k==0?a:b)+(k==0?radius:taper)*n,n,.10f+.045f*Mathf.Cos(p),.15f+.8f*k); }
            for(int j=0;j<5;j++) Strip(first+j,first+(j+1)%5,first+5+j,first+5+(j+1)%5);
        }
        void Blade(Vector3 root,float angle,float len,float halfWidth,float rise,float fall,bool head) {
            var dir=Rad(angle); var side=Rad(angle+Mathf.PI*.5f); int first=v.Count;
            for(int j=0;j<=5;j++) {
                float t=j*.2f, bow=t*t, width=halfWidth*Mathf.Max(.014f,Mathf.Sin((.12f+.88f*t)*Mathf.PI));
                var center=root+dir*(len*(.32f*t+.68f*bow))+Vector3.up*(rise*t-fall*bow)+side*(len*.05f*Mathf.Sin(t*Mathf.PI));
                var n=(Vector3.up-dir*(rise-2*fall*t)/Mathf.Max(.015f,len*(.32f+1.36f*t))).normalized;
                for(int k=-1;k<=1;k++) {
                    float u=(head?.8f:.45f)+k*.085f; Add(center+side*(k*width)+(k==0?Vector3.up*width*.28f:Vector3.zero),n+side*k*.24f,u,t);
                }
                if(j>0)for(int k=0;k<2;k++) { int a=first+(j-1)*3+k; Strip(a,a+3,a+1,a+4); }
            }
        }
        for(int stalk=0;stalk<6;stalk++) {
            float a=stalk*2.39996f, h=.5f+.49f*Mathf.Repeat(stalk*.618f+.21f,1); var dir=Rad(a);
            var foot=dir*(.023f+.045f*Mathf.Repeat(stalk*.38f,1)); var knee=foot+dir*h*.075f+Vector3.up*h*.56f;
            var tip=foot+dir*h*(.18f+.09f*Mathf.Sin(a))+Vector3.up*h;
            Stem(foot,knee,.0049f,.0035f); Stem(knee,tip,.0035f,.0019f);
            for(int j=0;j<4;j++) { var basePoint=Vector3.Lerp(foot,knee,j*.28f); float length=(.18f+.048f*j)*(.75f+.5f*h);
                Blade(basePoint,a+j*2.05f,length,.009f+.002f*(j%2),length*(1.05f+.25f*j),length*(.47f+.2f*(stalk%2)),false); }
            if(stalk==1 || stalk==3 || stalk==5) {
                var top=tip+dir*.035f+Vector3.up*.115f; Stem(tip,top,.0019f,.0009f);
                for(int j=0;j<9;j++) {
                    float t=(j+.5f)/9, yaw=a+j*2.4f; var basePoint=Vector3.Lerp(tip,top,t); var reach=(.049f-.02f*t)*Rad(yaw);
                    var joint=basePoint+reach+Vector3.up*(.019f+.011f*t); Stem(basePoint,joint,.0012f,.0007f);
                    Blade(joint,yaw,.027f,.0046f,.015f,.029f,true); Blade(joint,yaw+.42f,.022f,.0034f,.012f,.023f,true);
                }
            }
        }
        var mesh=new Mesh(); mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.RecalculateTangents();
        mesh=EastStreamScatterAssets.Store("FineBankReeds.asset",mesh);
        const int n=64; var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++) {
            float u=(x+.5f)/n,t=(y+.5f)/n; var low=u<.2f?new Color32(97,106,64,255):u<.65f?new Color32(84,100,56,255):new Color32(138,110,69,255);
            var high=u<.2f?new Color32(152,152,94,255):u<.65f?new Color32(163,162,97,255):new Color32(196,172,111,255);
            float rib=.07f*Mathf.Cos(u*176)+.055f*Mathf.Sin(u*468+Mathf.Sin(t*5)); pixels[y*n+x]=Color32.Lerp(low,high,Mathf.Clamp01(.19f+.58f*t+rib));
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp};tex.SetPixels32(pixels);tex.Apply(true);
        var mat=new Material(Shader.Find("Birchfold/Lookdev/East Stream Vegetation")){enableInstancing=true}; mat.SetTexture("_BaseMap",EastStreamScatterAssets.Store("FineBankReedPigment.asset",tex));
        mat=EastStreamScatterAssets.Store("FineBankReeds.mat",mat); return EastStreamScatterAssets.MeshPrefab(File,mesh,mat);
    }
}
