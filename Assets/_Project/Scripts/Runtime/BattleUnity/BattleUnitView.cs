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

        internal static BattleUnitView Spawn(string id, Transform parent, Vector3 point, Material skin,bool obstacle=false)
        {
            var go = new GameObject(id); go.transform.SetParent(parent, false); go.transform.position = point;
            var view = go.AddComponent<BattleUnitView>(); view.Id = id;
            var hit = go.AddComponent<CapsuleCollider>(); hit.isTrigger = true; hit.radius = .4f; hit.height = 1.8f; hit.center = Vector3.up * .9f;
            if(obstacle) {
                Part(PrimitiveType.Cube,.85f,new Vector3(1.35f,1.7f,.56f));
                hit.radius=.75f;
            } else {
                Part(PrimitiveType.Capsule, .76f, new Vector3(.66f,.74f,.56f));
                Part(PrimitiveType.Sphere, 1.60f, new Vector3(.44f,.47f,.43f));
            }
            return view;

            void Part(PrimitiveType type, float y, Vector3 scale)
            {
                var part = GameObject.CreatePrimitive(type); var c = part.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                part.transform.SetParent(go.transform,false); part.transform.localPosition = Vector3.up*y; part.transform.localScale = scale;
                var r = part.GetComponent<MeshRenderer>(); r.sharedMaterial = skin;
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
        TextMesh concealment;
        void LateUpdate()
        {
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
