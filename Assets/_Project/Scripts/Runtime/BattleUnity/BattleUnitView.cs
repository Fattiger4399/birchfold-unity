using System.Collections.Generic;
using Sin.BattleCore;
using Sin.BattleVfx;
using UnityEngine;

namespace Sin.BattleUnity
{
    public sealed class BattleUnitView : MonoBehaviour
    {
        public string Id { get; private set; }
        UnitState unit;
        Camera cam;
        int displayedHp, maxHp;
        bool removed;
        readonly List<(MeshRenderer renderer, Material material, MaterialPropertyBlock block, HitFlashController flash)> restore = new();

        internal static BattleUnitView Spawn(string id, Transform parent, Vector3 point, Material skin,bool obstacle=false,UnitState summon=null,int overlap=0)
        {
            var go = new GameObject(id); go.transform.SetParent(parent, false); go.transform.position = point;
            var view = go.AddComponent<BattleUnitView>(); view.Id = id;
            var hit = go.AddComponent<CapsuleCollider>(); hit.isTrigger = true; hit.radius = .4f; hit.height = 1.8f; hit.center = Vector3.up * .9f;
            Color? tint=null;
            float angle=overlap*2.39996f;
            Vector3 offset=summon?.Element!=null && overlap>0?new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.72f*Mathf.Sqrt(overlap):Vector3.zero;
            hit.center+=offset;
            if(summon?.HasTag("totem")==true){
                tint=summon.Element switch {"fire"=>new Color(1,.28f,.06f),"cold"=>Color.cyan,"lightning"=>Color.yellow,"slash"=>new Color(.3f,1,.6f),_=>new Color(.75f,.5f,.23f)};
                Part(PrimitiveType.Cylinder,.2f,new Vector3(.85f,.2f,.85f));
                Part(PrimitiveType.Cube,1.05f,new Vector3(.48f,1.5f,.48f));
                Part(PrimitiveType.Cube,1.75f,new Vector3(1.15f,.23f,.35f));
                Part(PrimitiveType.Sphere,2.05f,Vector3.one*.56f);
            }else if(summon?.HasTag("colossus")==true){
                tint=new Color(.75f,.54f,.27f);
                Part(PrimitiveType.Cube,.6f,new Vector3(.86f,1.2f,.72f));
                Part(PrimitiveType.Cube,1.7f,new Vector3(1.48f,1.05f,.9f));
                Part(PrimitiveType.Cube,2.45f,Vector3.one*.55f);
                for(int sign=-1;sign<=1;sign+=2)Part(PrimitiveType.Capsule,1.35f,new Vector3(.46f,.65f,.5f),sign*.83f);
            }else if(summon?.HasTag("undead")==true){
                bool bone=summon.HasTag("skeleton") || summon.Def.Id.EndsWith("dragon");
                tint=bone?new Color(.86f,.83f,.62f):new Color(.42f,.56f,.35f);
                if(summon.HasTag("hand")){
                    Part(PrimitiveType.Sphere,.48f,new Vector3(.65f,.7f,.33f));
                    for(int i=0;i<4;i++)Part(PrimitiveType.Capsule,.92f+.09f*Mathf.Sin(i),new Vector3(.11f,.38f,.12f),(i-1.5f)*.16f);
                }else{
                    float size=summon.HasTag("elite_undead")?1.45f:1;
                    Part(PrimitiveType.Capsule,.65f*size,new Vector3(bone?.26f:.78f,.68f,.49f)*size);
                    if(bone)for(int i=0;i<3;i++)Part(PrimitiveType.Cube,(.9f+i*.14f)*size,new Vector3(.65f,.07f,.32f)*size);
                    Part(PrimitiveType.Sphere,1.53f*size,new Vector3(.44f,.5f,.4f)*size);
                    for(int sign=-1;sign<=1;sign+=2)Part(PrimitiveType.Capsule,.96f*size,new Vector3(.16f,.38f,.19f)*size,sign*.42f*size);
                }
            }else if(summon?.HasTag("plant")==true){
                tint=new Color(.35f,.23f,.12f);
                Part(PrimitiveType.Capsule,.76f,new Vector3(.68f,.83f,.54f));
                for(int sign=-1;sign<=1;sign+=2)Part(PrimitiveType.Capsule,1.12f,new Vector3(.19f,.50f,.23f),sign*.46f);
                tint=new Color(.21f,.47f,.20f);
                Part(PrimitiveType.Sphere,1.95f,new Vector3(1.05f,.86f,.91f));
                for(int sign=-1;sign<=1;sign+=2)Part(PrimitiveType.Sphere,1.60f,new Vector3(.63f,.52f,.62f),sign*.43f);
            }else if(obstacle) {
                Part(PrimitiveType.Cube,.85f,new Vector3(1.35f,1.7f,.56f));
                hit.radius=.75f;
            } else {
                Part(PrimitiveType.Capsule, .76f, new Vector3(.66f,.74f,.56f));
                Part(PrimitiveType.Sphere, 1.60f, new Vector3(.44f,.47f,.43f));
            }
            return view;

            void Part(PrimitiveType type, float y, Vector3 scale,float x=0)
            {
                var part = GameObject.CreatePrimitive(type); var c = part.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                part.transform.SetParent(go.transform,false); part.transform.localPosition = new Vector3(x,y,0)+offset; part.transform.localScale = scale;
                var r = part.GetComponent<MeshRenderer>(); r.sharedMaterial = skin;
                if(tint.HasValue){var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",tint.Value);r.SetPropertyBlock(block);}
                if (id == "warden") part.AddComponent<DeploySolver>().SetImmediate(false);
                else if (id == "spitter" || id=="protagonist") { var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", id=="spitter" ? new Color(.46f,.1f,.54f) : new Color(.12f,.45f,.41f)); r.SetPropertyBlock(block); }
                part.AddComponent<HitFlashController>();
            }
        }

        internal static BattleUnitView AttachHero(Transform player, Material combatSkin)
        {
            var view = player.gameObject.AddComponent<BattleUnitView>(); view.Id = "protagonist";
            foreach (var r in player.GetComponentsInChildren<MeshRenderer>())
            {
                var original = r.sharedMaterial; var block = new MaterialPropertyBlock(); r.GetPropertyBlock(block);
                view.restore.Add((r,original,block,r.gameObject.AddComponent<HitFlashController>()));
                r.sharedMaterial = combatSkin;
                var combat = new MaterialPropertyBlock(); r.GetPropertyBlock(combat);
                if (original && original.HasProperty("_BaseColor")) combat.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                r.SetPropertyBlock(combat);
            }
            return view;
        }
        internal void ReleaseHero()
        {
            SetConcealed(false);
            if(formVisual)Destroy(formVisual);
            foreach (var s in restore) if (s.renderer) {
                s.flash.enabled = false; Destroy(s.flash); s.renderer.sharedMaterial = s.material; s.renderer.SetPropertyBlock(s.block);
            }
            if(concealment)Destroy(concealment.gameObject);
            restore.Clear(); enabled = false; Destroy(this);
        }
        internal void Bind(UnitState state, Camera camera) { unit = state; cam = camera; SyncHealth(); }
        internal void SyncHealth()
        {
            displayedHp = unit.HP; maxHp = unit.MaxHP; removed = !unit.Alive;
            if (unit.FactionId != "Player" && (removed || unit.Dying)) gameObject.SetActive(false);
        }
        internal void Deploy(bool visible)
        { foreach (var part in GetComponentsInChildren<DeploySolver>()) part.SetDeployed(visible); }

        readonly Dictionary<MeshRenderer,MaterialPropertyBlock> visibleColors=new();
        bool wasHidden;
        void SetConcealed(bool value) {
            if(value==wasHidden)return;
            wasHidden=value;
            if(value) {
                foreach(var part in GetComponentsInChildren<MeshRenderer>()) {
                    if(!part.sharedMaterial || !part.sharedMaterial.HasProperty("_BaseColor"))continue;
                    var original=new MaterialPropertyBlock();part.GetPropertyBlock(original);visibleColors[part]=original;
                    var shadow=new MaterialPropertyBlock();part.GetPropertyBlock(shadow);
                    shadow.SetColor("_BaseColor",new Color(.11f,.065f,.21f));part.SetPropertyBlock(shadow);
                }
            } else {
                foreach(var entry in visibleColors)if(entry.Key)entry.Key.SetPropertyBlock(entry.Value);
                visibleColors.Clear();
            }
        }
        GameObject formVisual;
        string appearance;
        void SyncAppearance()
        {
            string next=removed?null:unit?.Appearance;
            if(next==appearance)return;
            appearance=next;
            if(formVisual){formVisual.SetActive(false);Destroy(formVisual);}
            if(next==null)return;
            formVisual=new GameObject("Form "+next);
            formVisual.transform.SetParent(transform,false);
            var renderer=GetComponentInChildren<MeshRenderer>();
            if(!renderer)return;
            var material=renderer.sharedMaterial;
            Color color=next switch {"aura"=>new Color(1,.78f,.22f),"oni"=>new Color(.92f,.18f,.09f),
                "ghost"=>new Color(.5f,.79f,1),"stellar"=>new Color(.58f,.42f,1),"fox"=>new Color(1,.61f,.19f),_=>new Color(.24f,.82f,.39f)};
            void Part(PrimitiveType shape,Vector3 position,Vector3 scale,Quaternion rotation){
                var go=GameObject.CreatePrimitive(shape);
                var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                go.transform.SetParent(formVisual.transform,false);go.transform.localPosition=position;
                go.transform.localScale=scale;go.transform.localRotation=rotation;
                var mesh=go.GetComponent<MeshRenderer>();mesh.sharedMaterial=material;
                var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",color);mesh.SetPropertyBlock(block);
            }
            if(next=="aura"){
                for(int i=0;i<12;i++){float angle=i*Mathf.PI/6;Part(PrimitiveType.Sphere,new Vector3(Mathf.Sin(angle)*.8f,.14f,Mathf.Cos(angle)*.8f),new Vector3(.16f,.09f,.16f),Quaternion.identity);}
            } else if(next=="nature" || next=="grove" || next=="elder"){
                int branches=next=="elder"?3:next=="grove"?2:1;
                for(int side=-1;side<=1;side+=2)for(int n=0;n<branches;n++)
                    Part(PrimitiveType.Capsule,new Vector3(side*(.22f+.13f*n),1.76f+.17f*n,0),new Vector3(.13f,.32f,.14f),Quaternion.Euler(0,0,-side*31));
            } else {
                Part(PrimitiveType.Sphere,new Vector3(0,1.63f,.12f),new Vector3(.55f,.42f,.35f),Quaternion.identity);
                for(int sign=-1;sign<=1;sign+=2)Part(PrimitiveType.Cube,new Vector3(sign*.21f,1.91f,.07f),new Vector3(.11f,.39f,.14f),Quaternion.Euler(0,0,-sign*24));
            }
        }
        TextMesh concealment;
        void LateUpdate()
        {
            SyncAppearance();
            bool hidden=unit!=null && !removed && unit.HasFlag("hidden");
            SetConcealed(hidden);
            if(hidden && !concealment) {
                var label=new GameObject("Concealment");
                label.transform.SetParent(transform,false);
                label.transform.localPosition=Vector3.up*2.45f;
                concealment=label.AddComponent<TextMesh>();
                concealment.text="◈";concealment.characterSize=.16f;concealment.fontSize=42;
                concealment.anchor=TextAnchor.MiddleCenter;concealment.color=new Color(.68f,.52f,1);
            }
            if(concealment) {
                concealment.gameObject.SetActive(hidden);
                if(hidden && cam)concealment.transform.rotation=cam.transform.rotation;
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || unit == null || removed || !cam) return;
            var p = cam.WorldToScreenPoint(transform.position + 2.15f*Vector3.up); if (p.z <= 0) return;
            var rect = new Rect(p.x-22, Screen.height-p.y, 44, 5); var previous = GUI.color;
            GUI.color = Color.black; GUI.DrawTexture(rect, Texture2D.whiteTexture);
            rect.x++; rect.y++; rect.height -= 2; rect.width = 42f * displayedHp / maxHp;
            GUI.color = unit.FactionId == "Player" ? Color.cyan : new Color(1,.32f,.2f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = previous;
        }
    }
}
