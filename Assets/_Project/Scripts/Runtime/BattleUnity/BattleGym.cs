using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sin.BattleCore;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Sin.BattleUnity
{
    public sealed class BattleGym : MonoBehaviour
    {
        public const string EncounterId = "encounter.battle_gym";
        public TextAsset encounter;
        public TextAsset v04Roster;
        public string[] rosterClasses;
        public NavMeshData boardNavigation;
        public NavMeshAgent queryAgent;
        public Camera tacticalCamera;
        public UIDocument document;
        public BattleDirector director;
        ChapterPack chapter;
        JObject roster;
        VisualElement origins,classes,tools;
        Label pageLabel;
        VisualElement itemTools, itemSelectors;
        Button loadoutToggle;
        Button mode;
        int passiveIndex;
        string audition;
        int level=1;
        bool expanded;
        BattleCombatInput InputBar => director.GetComponent<BattleCombatInput>();
        public int Level => level;
        public void SetLevel(int rank) {
            if(!expanded || director.Engine==null)return;
            level=rank;director.Engine.SetPracticeLevel("protagonist",rank);InputBar.Refresh();UpdatePage();
        }
        public void SetPage(int page) { InputBar.SetPage(page);UpdatePage(); }
        void UpdatePage(){if(pageLabel!=null)pageLabel.text=$"SL {level}  ·  {InputBar.Page+1}/{InputBar.PageCount} 页";}
        static VisualElement Row(){var row=new VisualElement();row.style.flexDirection=FlexDirection.Row;row.style.alignItems=Align.Center;return row;}
        NavMeshDataInstance navigation;
        VisualElement bar;
        Label passive, reactions;
        FontAsset font;
        PanelSettings runtimePanel;
        readonly System.Collections.Generic.Queue<string> history = new();

        void Start()
        {
            navigation = NavMesh.AddNavMeshData(boardNavigation);
            var data = JObject.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"chapter1_release.json")));
            data["encounters"][EncounterId]=JObject.Parse(encounter.text);
            var dummy=(JObject)data["units"]["enemy.crazed_farmer"].DeepClone();
            dummy["id"]="practice.target"; dummy["presets"]=new JArray(); dummy.Remove("reactionSkillId"); dummy["stats"]["MAX_HP"]=250;
            data["units"]["practice.target"]=dummy; data["texts"]["practice.target"]="训练靶";
            chapter=PackLoader.Parse(data.ToString());
            runtimePanel=Instantiate(document.panelSettings);
            document.panelSettings=runtimePanel;
            var root=document.rootVisualElement;
            root.StretchToParentSize();
            foreach(var name in new[]{"Microsoft YaHei","SimHei","Noto Sans CJK SC"}) {
                var candidate=FontAsset.CreateFontAsset(name,"Regular",48);
                if(!candidate)continue;
                if(candidate.TryAddCharacters("训练靶守门人")) {font=candidate;break;}
                Destroy(candidate);
            }
            if(font)root.style.unityFontDefinition=new StyleFontDefinition(font);
            director.BindPractice(queryAgent,document,tacticalCamera,p=>bar!=null && bar.worldBound.Contains(BattleCombatInput.PanelPoint(root.panel,p)));
            root.Q("battleHudHost").style.top=100;
            bar=new VisualElement {name="gymToolbar"};
            bar.style.position=Position.Absolute; bar.style.left=0;bar.style.right=0;bar.style.top=0;bar.style.height=98;
            bar.style.backgroundColor=new Color(.065f,.11f,.12f,.97f);bar.style.flexDirection=FlexDirection.Column;bar.style.alignItems=Align.FlexStart;
            bar.style.paddingLeft=10;root.Add(bar);
            var first=Row();bar.Add(first);var second=Row();bar.Add(second);var log=Row();bar.Add(log);
            var title=new Label("战术训练场  ·  场地刻度 1 m");
            title.style.color=new Color(.94f,.84f,.65f);title.style.marginRight=8;first.Add(title);
            var tables=JObject.Parse(Resources.Load<TextAsset>("Combat/StartingOrigins").text);
            mode=new Button(()=>Restart(expanded?StartingOrigins.Default:"v04.class.warrior"));first.Add(mode);
            origins=Row();classes=Row();first.Add(origins);first.Add(classes);
            foreach(string id in StartingOrigins.Ids)origins.Add(new Button(()=>Restart(id)){text=(string)tables["texts"][id]});
            roster=JObject.Parse((v04Roster?v04Roster:Resources.Load<TextAsset>("V04Roster/Roster")).text);
            foreach(string key in rosterClasses?.Length>0?rosterClasses:ClassIds(roster))
                classes.Add(new Button(()=>Restart(key)){name=key,text=(string)roster["texts"][key]});
            tools=Row();second.Add(tools);
            itemTools=Row();first.Add(itemTools);itemSelectors=Row();
            loadoutToggle=new Button(()=>{
                bool opening=itemSelectors.style.display.value==DisplayStyle.None;
                itemSelectors.style.display=opening?DisplayStyle.Flex:DisplayStyle.None;
                classes.style.display=opening?DisplayStyle.None:DisplayStyle.Flex;
                loadoutToggle.text=opening?"返回职业":"演武装备";
            });
            itemTools.Add(loadoutToggle);itemTools.Add(itemSelectors);
            foreach(int rank in new[]{1,10,20})tools.Add(new Button(()=>SetLevel(rank)){text="SL "+rank});
            tools.Add(new Button(()=>SetPage(InputBar.Page-1)){text="上一页"});pageLabel=new Label();pageLabel.style.color=Color.white;tools.Add(pageLabel);
            tools.Add(new Button(()=>SetPage(InputBar.Page+1)){text="下一页"});
            tools.Add(new Button(AuditionPassive){text="逐项试演被动（换装重开）"});
            second.Add(new Button(Refill){text="补满 MP / 行动 / 弹匣 / 物品"});
            passive=new Label(); reactions=new Label();
            passive.style.color=new Color(.75f,.94f,.85f);reactions.style.color=new Color(.96f,.85f,.67f);
            passive.style.whiteSpace=WhiteSpace.NoWrap;log.style.height=24;log.Add(passive);log.Add(reactions); passive.style.height=24;passive.style.unityTextAlign=TextAnchor.MiddleLeft;
            director.GetComponent<BattleEventSequencer>().Presented+=OnPresented;
            Restart(StartingOrigins.Default);
        }

        public static string[] ClassIds(JObject tables) => ((JObject)tables["units"]).Properties()
            .Select(p=>p.Name).Where(id=>id.StartsWith("v04.class.",StringComparison.Ordinal)).ToArray();

        public void Restart(string id)
        {
            expanded=id.StartsWith("v04.class.",StringComparison.Ordinal);
            var definitions=roster;
            if(audition!=null && expanded) {
                definitions=(JObject)roster.DeepClone();
                string tag=(string)definitions["skills"][audition]["passiveRule"]["equipmentTag"];
                if(tag!=null){
                    var item=((JObject)definitions["items"]).Properties().Select(p=>p.Value).First(v=>v["tags"].Values<string>().Contains(tag));
                    var eq=(JArray)definitions["units"][id]["equipment"];
                    foreach(var old in eq.Where(e=>(string)definitions["items"][(string)e["itemId"]]["slot"]==(string)item["slot"]).ToArray())old.Remove();
                    eq.AddFirst(new JObject{["itemId"]=item["id"]});
                }
            }
            var pack=expanded ? RosterExpansion.Select(chapter,definitions,EncounterId,id) : OriginSelection.Select(chapter,EncounterId,id);
            origins.style.display=expanded?DisplayStyle.None:DisplayStyle.Flex;classes.style.display=tools.style.display=expanded?DisplayStyle.Flex:DisplayStyle.None;
            foreach(var choice in classes.Children().OfType<Button>())choice.SetEnabled(choice.name!=id);
            mode.text=expanded?"V0.4 演武  ⇄  罪孽四职业":"罪孽四职业  ⇄  V0.4 演武";
            director.StartPractice(pack,id);
            itemSelectors.Clear();itemSelectors.style.display=DisplayStyle.None;loadoutToggle.text="演武装备";
            if(expanded) {
                var actor=director.Engine.State.Unit("protagonist");
                AddSelector("口袋","pocket","attack_scroll");AddSelector("典籍","pocket","book");if(actor.ItemChoices("pocket","book").Length>0)AddSelector("试剂","pocket","consumable");
                AddSelector("主手","weapon",null);
                void AddSelector(string label,string slot,string tag) {
                    var choices=actor.ItemChoices(slot,tag);if(choices.Length<2)return;
                    int index=0;var button=new Button();itemSelectors.Add(button);
                    void RefreshLabel()=>button.text=label+" · "+pack.DisplayName(choices[index]);
                    button.clicked+=()=>{index=(index+1)%choices.Length;actor.SelectItem(slot,tag,choices[index]);InputBar.Refresh();RefreshLabel();};
                    RefreshLabel();
                }
            }
            itemTools.style.display=expanded && itemSelectors.childCount>0?DisplayStyle.Flex:DisplayStyle.None;
            history.Clear();reactions.text="  地表反应  —";if(expanded) {
                SetLevel(level);
                if(audition!=null && roster["skills"][audition]["passiveRule"]["stance"]!=null)
                    director.Engine.State.Unit("protagonist").ChoosePassiveStance(audition);
                var passiveNames=director.Engine.State.Unit("protagonist").ActivePassiveIds.Select(pack.Text).ToArray();
                passive.text="  生效被动  "+string.Join(" · ",passiveNames.Take(4))+(passiveNames.Length>4?$" 等 {passiveNames.Length} 项":"");
                passive.tooltip=string.Join(" · ",passiveNames);
                if(audition!=null) {
                    director.GetComponent<BattleEventSequencer>().Audition(audition,"protagonist");
                    reactions.text="  试演  "+pack.Text(audition);reactions.tooltip=pack.Text(audition+".description");
                }
            } else passive.text="  被动  "+pack.Text(pack.Units[id].PassiveId);
        }
        void AuditionPassive() {
            if(!expanded || director.Engine==null)return;
            string cls=director.StartingClassId;
            var list=roster["units"][cls]["skills"].Values<string>().Where(k=>roster["skills"][k]["passiveRule"]!=null).ToArray();
            if(list.Length==0)return;
            audition=list[passiveIndex++%list.Length];
            try {Restart(cls);}finally{audition=null;}
        }
        public void Refill()
        {
            if(director.Engine==null)return;
            director.Engine.RefillPracticeResources("protagonist");
            director.GetComponent<BattleCombatInput>().Refresh();
        }
        void OnPresented(BattleEvent e)
        {
            string message=e.Kind switch {
                "SkillCast" when expanded=>"施放 "+director.Engine.State.Pack.DisplayName(e.Detail),
                "Reaction"=>director.Engine.State.Pack.Text("reaction."+e.Detail),
                "ItemUsed"=>"调用 "+director.Engine.State.Pack.DisplayName(e.Detail),
                "ZoneCreated"=>"法阵 "+director.Engine.State.Pack.DisplayName(e.Detail)+" · "+e.Amount+" 轮",
                "ZoneExpired"=>"法阵结束 "+director.Engine.State.Pack.DisplayName(e.Detail), _=>null};
            if(message==null)return;history.Enqueue(message);
            if(history.Count>3)history.Dequeue();
            reactions.text="  战报  "+string.Join(" › ",history);
        }
        void OnDestroy()
        {
            if(navigation.valid)navigation.Remove();
            if(font)Destroy(font);
            if(runtimePanel)Destroy(runtimePanel);
        }
    }
}
