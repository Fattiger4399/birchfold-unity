using UnityEngine;

namespace Birchfold.Chapter2
{
    public sealed class BlackanvilJournal : MonoBehaviour
    {
        BlackanvilExploration session;
        Font font;
        GUIStyle title, text, small, button, badge;
        bool collapsed, map;
        Vector2 scroll;
        static readonly Color Ink = new(.055f,.084f,.099f,.95f), Gold = new(.94f,.74f,.44f), Ivory = new(.94f,.93f,.86f);
        const float Margin = 24, PanelWidth = 304;
        float Scale => Mathf.Min(Screen.width/1280f,Screen.height/720f);
        float Width => Screen.width/Scale;
        float Height => Screen.height/Scale;
        Rect Panel => new(Width-PanelWidth-Margin,Margin,PanelWidth,collapsed ? 46 : map ? 428 : 140);

        void Awake() { session = GetComponent<BlackanvilExploration>(); }
        public bool BlocksPointer(Vector3 mouse) => session.Card != null ||
            Panel.Contains(new Vector2(mouse.x/Scale,(Screen.height-mouse.y)/Scale)) ||
            (session.Nearby!=null && PromptRect().Contains(new Vector2(mouse.x/Scale,(Screen.height-mouse.y)/Scale)));

        void Styles()
        {
            if (text != null) return;
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","PingFang SC","Noto Sans CJK SC","SimHei","Arial"},18);
            GUIStyle Label(int size, Color color, bool bold = false)
            {
                var style = new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,alignment=TextAnchor.MiddleLeft,
                    fontStyle=bold?FontStyle.Bold:FontStyle.Normal,padding=new RectOffset(0,0,0,0)};
                style.normal.textColor=color;
                return style;
            }
            title=Label(19,Ivory,true); text=Label(15,Ivory); small=Label(12,Gold); badge=Label(13,Gold,true);
            badge.alignment=TextAnchor.MiddleCenter;
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=13,alignment=TextAnchor.MiddleCenter};
            button.normal.textColor=Ivory;
        }

        static void Fill(Rect rect,Color color)
        {
            var previous=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=previous;
        }

        void OnGUI()
        {
            if (!session || session.LocalSite==null) return;
            Styles();
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            try
            {
                if (session.Card != null) { DrawCard(); return; }
                DrawPanel();
                const string controls="WASD / 左键 移动    ·    滚轮 缩放    ·    中键 / Q E 旋转    ·    E 交互";
                float y=Height-55;
                Fill(new Rect(Margin,y,558,33),Ink);
                GUI.Label(new Rect(Margin+13,y,534,33),controls,text);
                if (session.Riding!=null)
                {
                    var r = new Rect((Width-180)/2,Height-110,180,33);
                    Fill(r,Ink); GUI.Label(r,"绞盘运行中   "+session.RideTime.ToString("0.0")+" s",badge);
                }
                else if (session.Nearby!=null)
                {
                    var r=PromptRect();
                    Fill(r,Ink);
                    if (GUI.Button(r,Prompt(session.Nearby),badge)) session.Interact(session.Nearby);
                }
            }
            finally { GUI.matrix=previous; }
        }

        string Prompt(FieldPoint p) => p.action switch {
            SiteAction.Clue=>"[E] 调查 · "+p.name, SiteAction.Winch=>"[E] 乘坐绞盘缆车",
            SiteAction.Interior=>"[E] 进入 · "+p.name+"\n"+p.note.Split('\n')[0], _=>"[E] 遭遇 · "+p.name };

        Rect PromptRect()
        {
            var p=session.tactical.WorldToScreenPoint(session.Nearby.ground+Vector3.up*1.8f);
            float w=Mathf.Min(405,Width-50);
            float x=p.z>0 ? p.x/Scale : Width/2, y=p.z>0 ? (Screen.height-p.y)/Scale : Height*.68f;
            float h=session.Nearby.action==SiteAction.Interior ? 74 : 33;
            return new Rect(Mathf.Clamp(x-w/2,12,Width-w-12),Mathf.Clamp(y-h-5,165,Height-h-70),w,h);
        }

        void DrawPanel()
        {
            Rect r=Panel;
            Fill(r,Ink); Fill(new Rect(r.x,r.y,3,r.height),Gold);
            var x=r.x+16; var y=r.y;
            GUI.Label(new Rect(x,y+5,225,35),"第二章  /  黑砧矿镇",title);
            if (GUI.Button(new Rect(r.xMax-43,y+9,30,26),collapsed?"+":"−",button)) collapsed=!collapsed;
            if (collapsed) return;
            var player=session.traveler.position;
            string sector=player.x<355?"西坡生活区":player.x<650?"中部深谷矿区":"东崖加工区";
            GUI.Label(new Rect(x,y+43,270,25),sector+"     海拔 "+player.y.ToString("0")+" m",text);
            GUI.Label(new Rect(x,y+69,270,23),"POI "+session.LocalSite.id+" · "+session.LocalSite.name,small);
            GUI.Label(new Rect(x,y+100,125,30),"调查手记   "+session.journal.Count+" / 10",text);
            GUI.enabled=session.Riding==null;
            if (GUI.Button(new Rect(x+139,y+100,132,30),map?"收起地点列表":"传送至地点  ▾",button)) map=!map;
            if (map)
                for (int i=0; i<session.sites.Length; i++)
                {
                    var site=session.sites[i];
                    if (GUI.Button(new Rect(x+(i%2)*137,y+141+(i/2)*31,133,28),site.id+"  "+site.name,button)
                        && session.TravelTo(site.id)) map=false;
                }
            GUI.enabled=true;
        }

        void DrawCard()
        {
            var card=session.Card;
            bool combat=session.Battle!=null;
            float w=combat?710:590,h=combat?474:302;
            var r=new Rect((Width-w)/2,(Height-h)/2,w,h);
            Fill(new Rect(0,0,Width,Height),new Color(.02f,.03f,.04f,.36f));
            Fill(r,Ink); Fill(new Rect(r.x,r.y,r.width,3),Gold);
            float x=r.x+23,y=r.y+16;
            GUI.Label(new Rect(x,y,w-46,24),"黑砧矿镇   /   "+card.site+"   /   "+
                (combat?"交战":card.action==SiteAction.Clue?"田野手记":card.action==SiteAction.Interior?"室内调查":card.action==SiteAction.Winch?"矿运索道":"遭遇简报"),small);
            GUI.Label(new Rect(x,y+27,w-46,38),card.name,title);
            if (combat) DrawBattle(x,y,w);
            else GUI.Label(new Rect(x,y+70,w-46,h-140),card.note,text);
            float bottom=r.yMax-51;
            if (!combat && card.action==SiteAction.Encounter && GUI.Button(new Rect(x,bottom,140,32),"开始战斗",button)) session.StartBattle();
            if (card.action==SiteAction.Winch)
            {
                int col=0;
                foreach (var line in session.cables)
                {
                    if (line.west!=card.site && line.terminal!=card.site) continue;
                    string id=line.west==card.site ? line.terminal : line.west;
                    string name=System.Array.Find(session.sites,s=>s.id==id).name;
                    if (GUI.Button(new Rect(x+col++*153,bottom,148,32),"前往 "+id+" · "+name,button)) session.Board(line);
                }
            }
            if (GUI.Button(new Rect(r.xMax-173,bottom,150,32),combat?"退出战斗 · 返回探索":"合上手记  [Esc]",button))
            { session.CloseCard(); scroll=Vector2.zero; }
        }

        void DrawBattle(float x,float y,float w)
        {
            var fight=session.Battle;
            var engine=fight.engine;
            string state=engine.State.Winner!=null ? (engine.State.Winner=="Player"?"战斗胜利":"战斗结束") :
                engine.AwaitingCommand ? "行动者 · "+engine.State.Pack.DisplayName(engine.State.Unit(engine.ActiveUnitId).Def.Id) : "敌方行动中";
            GUI.Label(new Rect(x,y+69,w-50,26),"第 "+engine.State.Round+" 轮      "+state,text);
            GUI.Label(new Rect(x,y+100,279,235),fight.Roster,text);
            var view=new Rect(x+302,y+102,354,232);
            scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,329,Mathf.Max(230,fight.orders.Count*33)));
            for (int i=0;i<fight.orders.Count;i++)
                if (GUI.Button(new Rect(0,i*33,326,30),fight.orders[i].label,button))
                { fight.Execute(i); scroll=Vector2.zero; break; }
            GUI.EndScrollView();
            GUI.Label(new Rect(x,y+339,w-48,50),fight.Report??"等待行动",small);
        }

        void OnDestroy() { if (font) Destroy(font); }
    }
}
