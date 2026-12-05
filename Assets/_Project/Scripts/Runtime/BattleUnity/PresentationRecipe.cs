using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sin.BattleUnity
{
    internal sealed class PresentationRecipe
    {
        public readonly string Template,Variant;
        public readonly Color Tint;
        readonly int segments;
        static Color Palette(string id) => id switch {
            "slash"=>new Color(1,.78f,.54f), "blunt"=>new Color(.98f,.47f,.18f), "pierce"=>new Color(.9f,.91f,.66f),
            "fire"=>new Color(1,.23f,.055f), "cold"=>new Color(.25f,.85f,1), "lightning"=>new Color(.96f,.88f,.16f),
            "holy"=>new Color(1,.81f,.28f), "shadow"=>new Color(.8f,.22f,.91f), _=>new Color(.44f,.61f,1)
        };
        internal bool InheritElement { get; }
        PresentationRecipe(PresentationRecipe original,string element){
            Template=original.Template;Variant=original.Variant;Tint=Palette(element);segments=original.segments;
        }
        internal PresentationRecipe ForElement(string element)=>string.IsNullOrEmpty(element)?this:new PresentationRecipe(this,element);
        internal PresentationRecipe(JToken recipe) {
            InheritElement=(bool?)recipe["inheritElement"]==true;
            Template=(string)recipe["template"];Variant=(string)recipe["variant"];Tint=Palette((string)recipe["element"]);
            segments=Mathf.Clamp((int)recipe["segments"],1,12);
        }
        static LineRenderer Stroke(Transform root,Material material,Color color,float width,int count) {
            var go=new GameObject("Stroke");go.transform.SetParent(root,false);
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;
            var block=new MaterialPropertyBlock();block.SetVector("_FxTint",(Vector4)(color*1.7f));line.SetPropertyBlock(block);
            line.startWidth=line.endWidth=width;line.numCornerVertices=3;line.numCapVertices=3;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.positionCount=count;return line;
        }
        static LineRenderer Ring(Transform root,Material m,Color c,float radius,int sides=48,float height=.05f,float width=.055f) {
            var line=Stroke(root,m,c,width,sides);line.loop=true;
            for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,height,Mathf.Sin(a)*radius));}
            return line;
        }
        internal GameObject Rune(Transform parent,Vector3 point,float radius,Material material) {
            var root=new GameObject("Environment rune");root.transform.SetParent(parent,false);root.transform.position=point;
            Ring(root.transform,material,Tint,radius); Ring(root.transform,material,Tint,radius*.83f,64,.06f,.025f);
            Ring(root.transform,material,Tint,radius*.72f,3,.07f,.042f);
            Ring(root.transform,material,Tint,radius*.72f,3,.075f,.042f).transform.localRotation=Quaternion.Euler(0,60,0);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var mark=Stroke(root.transform,material,Tint,.065f,2);mark.SetPositions(new[]{d*radius*.86f+Vector3.up*.08f,d*radius*1.06f+Vector3.up*.08f});}
            return root;
        }
        internal IEnumerator Play(Transform parent,Material material,Vector3 from,Vector3 aim,Vector3[] targets,float radius,Transform mover=null,Vector3[] path=null) {
            if(!parent || !material)yield break;
            var root=new GameObject(Template);root.transform.SetParent(parent,false);
            if(targets.Length==0)targets=new[]{aim};
            try {
                var lines=new List<LineRenderer>(); var rings=new List<Transform>();
                var ghosts=new List<Transform>();
                bool projectile=Template=="ProjectileBeamSky",slash=Template=="MeleeSlash" || Template=="DashStrike";
                if(Template=="DashStrike" && path?.Length>1) {
                    for(int n=1;n<5;n++) {
                        var ring=Ring(root.transform,material,Tint,.36f,18,.12f,.05f);
                        ring.transform.position=path[Mathf.RoundToInt((path.Length-1)*n/5f)];
                        ghosts.Add(ring.transform);
                    }
                }
                if(projectile || slash) {
                    int count=Math.Max(segments,targets.Length);
                    for(int j=0;j<count;j++)lines.Add(Stroke(root.transform,material,Tint,Variant=="beam"?.14f:.075f,14));
                } else if(Template=="GroundZoneDecal" || Template=="SummonSpawn") {
                    var rune=Rune(root.transform,aim,Mathf.Max(1.2f,radius),material).transform;
                    rings.Add(rune);
                    if(Template=="SummonSpawn") {
                        for(int j=0;j<4;j++) {
                            var corner=new Vector3(j%2==0?-.65f:.65f,0,j<2?-.45f:.45f);
                            var pillar=Stroke(rune,material,Tint,.065f,3);
                            pillar.SetPositions(new[]{corner,corner+Vector3.up*1.5f,corner*.55f+Vector3.up*1.95f});
                        }
                    }
                } else {
                    foreach(var dest in targets) {
                        var holder=new GameObject("Aura");holder.transform.SetParent(root.transform,false);holder.transform.position=dest;
                        for(int j=0;j<3;j++) {
                            var ring=Ring(holder.transform,material,Tint,.7f+.12f*j,40,.15f+.24f*j);
                            if(Variant=="shield")ring.transform.localRotation=Quaternion.Euler(60*j,0,0);
                        }
                        if(Variant=="charge") {
                            for(int k=0;k<4;k++){
                                var pod=Stroke(holder.transform,material,Tint,.12f,2);
                                var p=new Vector3((k-1.5f)*.22f,1.12f,.35f);
                                pod.SetPositions(new[]{p,p+Vector3.up*.36f});
                            }
                        }
                        if(Variant=="heal" || Variant=="revive") {
                            for(int k=0;k<5;k++){
                                var ray=Stroke(holder.transform,material,Tint,.07f,2);var angle=2*Mathf.PI*k/5;
                                var p=new Vector3(Mathf.Cos(angle)*.44f,.1f,Mathf.Sin(angle)*.44f);
                                ray.SetPositions(new[]{p,p+Vector3.up*(Variant=="heal"?2.6f:1.5f)});
                            }
                        }
                        rings.Add(holder.transform);
                    }
                }
                if(Variant=="impact")foreach(var dest in targets) {
                    var wave=Ring(root.transform,material,Tint,1.15f,36,.1f,.085f);
                    wave.transform.position=dest;rings.Add(wave.transform);
                }
                float duration=slash?.52f:projectile?.64f:.82f;float start=Time.unscaledTime;
                do {
                    float t=Mathf.Clamp01((Time.unscaledTime-start)/duration);
                    if(mover && path?.Length>1) {
                        float progress=Mathf.Min(1,t/.62f)*(path.Length-1);int idx=Mathf.FloorToInt(progress);
                        mover.position=Vector3.Lerp(path[idx],path[Math.Min(idx+1,path.Length-1)],progress-idx);
                    }
                    for(int g=0;g<ghosts.Count;g++)ghosts[g].localScale=Vector3.one*Mathf.Clamp01(1.5f-Mathf.Abs(t*5-g));
                    for(int j=0;j<lines.Count;j++) {
                        var end=targets[j%targets.Length]+Vector3.up*.9f;
                        float beat=Mathf.Clamp01((t-j*.32f/lines.Count)/.68f);
                        for(int k=0;k<14;k++) {
                            float q=k/13f;Vector3 p;
                            if(projectile) {
                                float u=Variant=="beam"?q:Mathf.Clamp01(beat-(1-q)*.28f);
                                var origin=Variant=="sky"?end+Vector3.up*5:from;
                                p=Vector3.Lerp(origin,end,u);
                                float arch=Variant=="arc"?2f:Variant=="homing"?.75f:.1f;
                                p+=Vector3.up*(Mathf.Sin(u*Mathf.PI)*arch);
                                if(Variant=="homing")p+=Vector3.right*(Mathf.Sin(u*Mathf.PI)*(j%2==0?1:-1));
                            } else {
                                float angle=(q*.75f+beat)*Mathf.PI*(Variant=="sweep"?2:1);
                                var center=Template=="DashStrike"?Vector3.Lerp(from,end,beat):end;
                                p=center+new Vector3(Mathf.Cos(angle)*1.2f,Variant=="sweep"?0:.55f*Mathf.Sin(angle),Mathf.Sin(angle)*.9f);
                            }
                            lines[j].SetPosition(k,root.transform.InverseTransformPoint(p));
                        }
                    }
                    foreach(var ring in rings) {
                        ring.localScale=Vector3.one*(.62f+.44f*Mathf.Sin(t*Mathf.PI*.6f));
                        ring.Rotate(0,Time.unscaledDeltaTime*60,0,Space.World);
                    }
                    yield return null;
                }while(parent && Time.unscaledTime-start<duration);
                if(mover && path?.Length>1)mover.position=path[path.Length-1];
                foreach(var p in targets)SpellParticles.Burst(p+Vector3.up*.45f,Vector3.up,Tint,10,material);
            } finally {if(root)UnityEngine.Object.Destroy(root);}
        }
    }
}

