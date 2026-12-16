using UnityEngine;

public sealed partial class Inspection
{
    static readonly Color Amber=new(1,.76f,.4f), Cream=new(.98f,.93f,.8f), Mint=new(.52f,1,.68f),
        Dark=new(.023f,.053f,.055f,.96f), Tint=new(.24f,.31f,.29f,.9f);
    GUIStyle type;
    float scale;
    Vector2 Point(float x,float y,float z)
    {
        var p=lens.WorldToScreenPoint(new Vector3(x,y,z));
        return new Vector2((p.x-Screen.width*.5f)/scale+640,(Screen.height*.5f-p.y)/scale+360);
    }

    void Fill(Rect r,Color c)
    {
        GUI.color=c;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Say(float x,float y,string text,int size,Color color,float width=900)
    {
        type.fontSize=size;
        type.normal.textColor=color;
        GUI.Label(new Rect(x-width/2,y-size,width,size*2),text,type);
    }

    bool Button(float x,float y,float w,string label,bool enabled=true,bool main=false)
    {
        var r=new Rect(x-w/2,y-21,w,42);
        bool hover=enabled && r.Contains(Event.current.mousePosition);
        Fill(r,hover?Cream:main && enabled?Amber:Dark);
        Fill(new Rect(r.x,r.yMax-2,w,2),enabled?Amber:Tint);
        Say(x,y,label,17,!enabled?Color.gray:hover || main?Dark:Cream,w);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void Panel(string title,string tag)
    {
        Fill(new Rect(-1600,-1600,4500,4000),new Color(.01f,.018f,.018f,.65f));
        Box(640,360,806,450,Dark,8);
        Box(640,139,790,3,Brass,0);
        for(int i=-1;i<=1;i+=2)
        {
            Box(640+i*382,156,6,6,Tint);
            Box(640+i*382,564,6,6,Tint);
        }
        Say(640,175,tag,16,Amber);
        Say(640,225,title,33,Cream);
        Box(640,261,698,1,Tint);
    }

    void OnGUI()
    {
        if(type==null) type=new GUIStyle { font=font,alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip };
        scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        if(!roaming && page==Page.Play && (run.Playing || busy) && !help) Monitor();
        if(help) { Notebook(); return; }
        if(page==Page.Files) { Files(); return; }
        if(Training)
        {
            if(busy) return;
            if(!roaming && Event.current.type==EventType.Repaint)
            {
                if(run.Status==Trial.State.Play) Controls();
                else Decision();
            }
            PracticeHud();
            return;
        }
        if(roaming) { RoamHud(); return; }
        if(page==Page.End)
        {
            Panel(ending,"석방 기록     /     "+Trial.Files[run.File]);
            Mark(Icon.Door,640,299,45,Mint);
            Say(640,341,Accounts[run.File],16,Cream);
            Stats();
            Stat(Icon.Book,640,431,$"{unlocked+1} / 5",Amber);
            if(Button(640,485,320,"수감 기록 열기",true,true)) OpenFiles();
            return;
        }
        if(page==Page.Seat) { Title(); return; }
        if(busy) return;
        if(run.Status==Trial.State.Play) Controls();
        else Decision();
    }

    static readonly Color[] Ink=System.Array.ConvertAll(Trial.Colors,hex=>{
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        return c;
    });
    static readonly Icon[] ToolIcon={Icon.Eye,Icon.Porcelain,Icon.Relay,Icon.Bolt,Icon.Chain,Icon.Magnet,Icon.Book,Icon.Fan,Icon.Pump,Icon.Warning};

    void Marble(Trial.Kind kind,float x,float y,float d)
    {
        Box(x,y,d,d,kind==Trial.Kind.Death?Coral:Cream,d/2);
        Box(x,y,d-3,d-3,Ink[(int)kind],d/2);
        Box(x-d*.14f,y-d*.18f,d*.18f,d*.18f,Color.white,d/2);
    }

    void Payout()
    {
        float t=Time.time-cascadeStart;
        float f=Mathf.SmoothStep(0,1,t/.42f);
        bool big=run.Factor>=1000;
        for(int i=0;i<(big?54:28);i++)
        {
            float angle=i*2.4f;
            float r=(240+14*(i%13))*(1-Mathf.Exp(-t*5));
            float x=640+Mathf.Sin(angle)*r;
            float y=292-Mathf.Cos(angle)*r*.68f-86*t+162*t*t;
            Box(x,y,3+i%3,6+i%8,new Color(1,.51f+.1f*(i%5),.19f,1-t*.73f),1);
        }
        Box(640,295,478,173,Shadow,8);
        Box(640,210,454,3,Amber);
        Box(640,380,454,3,Amber);
        Say(640,244,big?"J  A  C  K  P  O  T":"O  V  E  R  D  R  I  V  E",20,Amber);
        long value=f>=1?run.Pending:(long)(run.Pending*(double)f);
        Say(640,295,value.ToString("N0"),38+Mathf.RoundToInt(6*f),Cream);
        Say(640,347,$"× {run.Factor:#,##0.##}",25,Amber);
    }

    void Monitor()
    {
        var p=Point(-.739f,1.329f,-.288f);
        if(struck)
        {
            float x=run.Scars>=2?255:640;
            Box(x,282,380,120,Shadow,8);
            Say(x,253,run.Scars==3?"집 행   개 시":$"사 망   기 록     {run.Scars} / 3",22,Coral);
            Say(x,303,run.Scars==3?"3   /   3":atRisk>0?$"− {atRisk:N0}":$"남은 기회   {run.Springs}",27,Cream);
            return;
        }
        if(rolling) { Payout(); return; }
        if(!Training)
        {
            Box(565,47,508,72,Shadow,6);
            Say(375,39,$"DAY  {run.Day} / 7",18,Amber);
            Say(551,40,$"{run.Paid:N0}  /  {run.Goal:N0}",18,run.Met?Mint:Cream);
            Mark(Icon.Spring,738,40,24,Amber);
            Say(777,40,run.Springs.ToString(),20,Cream);
            Box(565,69,466,5,Tint,1);
            float w=466*Mathf.Min(1,(float)run.Paid/run.Goal);
            if(w>0) Box(332+w/2,69,w,5,Mint,1);
        }
        if(busy && chainStep<0)
        {
            Color color=run.Scars==2?Coral:Amber;
            for(int j=0;j<9;j++) Box(p.x+(j-4)*16,p.y-15,9,8+29*Mathf.Abs(Mathf.Sin(Time.time*9+j*.8f)),color,1);
            Say(p.x,p.y+31,$"{atRisk:N0}",19,color);
            return;
        }
        Color glow=run.Factor>=100?Amber:Mint;
        Say(p.x,p.y-48,run.Active?"미 정 산":"기 본 금",15,Mint);
        long cash=chainStep>=0?run.Chain[chainStep].cash:run.Active?run.Pending:run.Unit;
        Say(p.x,p.y-18,cash.ToString("N0"),cash>=1000000000?19:24,glow);
        Say(p.x,p.y+13,$"× {run.Factor:#,##0.##}",run.Factor>1000000000?15:18,Amber);
        if(run.Known>0)
        {
            Mark(Icon.Eye,p.x-59,p.y+45,22,Cream);
            for(int i=0;i<run.Known;i++) Marble(run.Preview(i),p.x-8+i*42,p.y+45,22);
        }
        else if(run.Remaining>0)
        {
            Mark(Icon.Warning,p.x-70,p.y+45,21,Coral);
            Say(p.x+13,p.y+45,$"{run.Black}/{run.Remaining}    {100f*run.Black/run.Remaining:0.#}%",17,Coral);
        }
        if(chainStep>=0)
        {
            var entry=run.Chain[chainStep];
            Box(640,284,334,103,Shadow,7);
            Say(640,259,entry.label,18,Amber);
            Say(640,303,entry.cash.ToString("N0"),30,glow);
        }
        else if(run.Active && !Training && Time.time>=messageUntil)
        {
            Box(640,115,308,45,Shadow);
            Marble(run.Balls[run.Tray[run.Tray.Count-1]].Kind,513,115,23);
            Say(656,115,$"{run.Tray.Count}연속     {run.Pending:N0}",19,glow);
        }
    }

    void Valve(bool purge)
    {
        if(!run.Valve(purge)) return;
        machine.Clack();
        machine.Arrange(run);
        Notify(purge?Icon.Black:Icon.White,purge?"검정  -1":"일반  +2");
    }

    static Rect Card(int i) => new(150+248*(i%4),198+191*(i/4),236,179);

    void Shop()
    {
        Fill(new Rect(-1600,-1600,4500,4000),new Color(.01f,.018f,.018f,.76f));
        Box(640,390,1030,566,Dark,8);
        Box(640,109,1018,3,Brass,0);
        Mark(Icon.Cabinet,180,152,36,Amber);
        Say(294,151,"부품 배급기",28,Cream);
        Stat(Icon.Ticket,522,154,run.Tickets.ToString("00"),Amber);
        Say(742,152,"장착   /   클릭 시 폐기",15,Dim);
        for(int i=0;i<Trial.Slots;i++)
        {
            float x=888+62*i;
            Box(x,152,48,48,Tint);
            Box(x,152,46,46,Shadow);
            if(i<run.Tools.Count)
            {
                var hit=new Rect(x-24,128,48,48);
                Mark(hit.Contains(Event.current.mousePosition)?Icon.Fail:ToolIcon[(int)run.Tools[i]],x,152,30,Mint);
                if(!Training && GUI.Button(hit,GUIContent.none,GUIStyle.none)) {run.Remove(i); machine.Clack(); return;}
            }
            else Say(x,151,"+",22,Dim);
        }
        for(int i=0;i<8;i++)
        {
            Rect r=Card(i);
            bool item=i<5;
            var tool=item?run.Stock[i]:default;
            bool owned=item && run.Tools.Contains(tool);
            int cost=item?Trial.Prices[(int)tool]:i==5?3:i==6?2:1;
            string name=item?Trial.ToolNames[(int)tool]:i==5?"배전반 승압":i==6?"기록 제거":"재입고";
            string effect=item?Trial.Descriptions[(int)tool]:i==5?$"장비 배율  ×{1<<run.Level}   →   ×{1<<Mathf.Min(run.Level+1,6)}":i==6?$"사망 기록   {run.Scars} / 3   →   -1":"부품 5종 교체";
            Icon icon=item?ToolIcon[(int)tool]:i==5?Icon.Battery:i==6?Icon.Shield:Icon.Cabinet;
            bool active=cost<=run.Tickets && (item?!owned && run.Tools.Count<Trial.Slots:i==5?run.Level<6:i==6?run.CanClean:true)
                && (!Training || item && tool==Trial.Tool.Eye);
            bool hover=active && r.Contains(Event.current.mousePosition);
            Color tint=owned?Mint:active?Amber:Dim;
            float x=r.center.x,y=r.y;
            Box(x,y+89.5f,r.width,r.height,hover?Cream:owned?Mint:Tint,5);
            Box(x,y+89.5f,r.width-3,r.height-3,hover?new Color(.18f,.16f,.11f):Dark,4);
            Say(x-89,y+22,$"0{i+1}",14,Dim);
            Mark(icon,x,y+37,44,tint);
            Say(x,y+80,name,20,Cream);
            Say(x,y+111,effect,16,owned?Mint:active?Cream:Dim,225);
            Box(x,y+150,208,34,hover?Cream:active?Amber:Shadow);
            Color ink=active?Dark:tint;
            Mark(owned?Icon.Check:Icon.Ticket,x-39,y+150,23,ink);
            Say(x+18,y+149,owned?"장착됨":item && run.Tools.Count>=Trial.Slots?"장착 한도":cost+(item?"   구매":"   사용"),16,ink);
            if(active && GUI.Button(r,GUIContent.none,GUIStyle.none))
            {
                if(item) run.Purchase(tool);
                else if(i==5) run.Upgrade();
                else if(i==6) run.Clean();
                else run.Reroll();
                machine.Ring();
                return;
            }
        }
        if(run.ShoppingInCell) Say(325,620,drawer?"전실 개방 도면  획득":"전실 도면   /   DAY 03",16,Amber);
        if(Button(640,620,339,run.ShoppingInCell?"추첨기로 복귀":$"DAY  {run.Day+1}     /     다음 계약",true,true)) Next();
    }

    void Stats()
    {
        Stat(Icon.Draw,537,381,run.Draws+"회",Mint);
        Stat(Icon.Clock,738,381,$"{(int)seconds/60:00}:{(int)seconds%60:00}",Mint);
    }

    void Decision()
    {
        switch(run.Status)
        {
            case Trial.State.Cleared:
                Panel("몸값 납부 완료",$"DAY   {run.Day}  /  7");
                for(int i=0;i<7;i++)
                {
                    float x=640+(i-3)*78;
                    if(i>0) Box(x-39,310,32,2,i<=run.Stage?Mint:Tint);
                    Box(x,310,46,46,i<=run.Stage?Mint:Tint,23);
                    Box(x,310,42,42,i==run.Stage?Mint:Dark,21);
                    Say(x,309,(i+1).ToString(),19,i==run.Stage?Dark:i<run.Stage?Mint:Dim);
                }
                Say(513,365,"정산 총액",15,Dim);
                Say(811,365,"배급권",15,Amber);
                Say(513,407,run.Paid.ToString("N0"),27,Cream);
                Mark(Icon.Ticket,777,411,34,Amber);
                Say(834,408,"+"+Mathf.CeilToInt(run.Award*Mathf.Clamp01((Time.time-clearedAt)*2)),32,Amber);
                if(Button(640,490,312,run.Final?"철문 개방":"부품 배급기",true,true)) Next();
                break;
            case Trial.State.Reward: Shop(); break;
            case Trial.State.Failed:
                Panel(run.Scars==3?"집행 완료":"미납 처리",$"DAY   {run.Day}   /   계약 파기");
                for(int i=0;i<3;i++)
                {
                    Box(574+i*66,311,44,44,Tint,22);
                    if(i<run.Scars) Marble(Trial.Kind.Death,574+i*66,311,43);
                }
                Stats();
                Say(640,436,$"정산   {run.Paid:N0}    /    {run.Goal:N0}",19,Coral);
                if(Button(640,505,300,"다시 눈뜨기",true,true)) ResetRun(run.File);
                break;
            case Trial.State.Released:
                Panel("철문이 열렸다","석방 승인     /     "+Trial.Files[run.File]);
                Mark(Icon.Door,640,315,56,Mint);
                Stat(Icon.Ticket,900,401,run.Tickets.ToString(),Amber);
                if(Button(640,401,362,drawer?"전실 개방   /   도면":"전실 개방   /   배급권 3",drawer || run.Tickets>=3)) Exit(true);
                if(Button(640,483,340,"혼자 나간다",true,true)) Exit(false);
                break;
        }
    }

    void OpenFiles() { beforeFiles=page; page=Page.Files; }

    void Files()
    {
        Panel("수감 기록",$"열람 가능    {unlocked+1} / 5");
        for(int i=0;i<5;i++)
        {
            float y=302+i*51;
            Mark(i<=unlocked?Icon.Book:Icon.Lock,372,y,23,i<=unlocked?Amber:Dim);
            if(Button(640,y,460,i<=unlocked?Trial.Files[i]:"미개봉 기록",i<=unlocked)) {ResetRun(i);return;}
        }
        if(Button(1170,55,140,"뒤로")) page=beforeFiles;
    }

    static readonly (Icon icon,string key,string label)[] bindings={
        (Icon.Mouse,"WASD","이동 · 시점"),(Icon.Draw,"Space","추첨 · 연속"),(Icon.Shield,"Enter","정산"),
        (Icon.Door,"E","조사 · 착석 · 기립"),(Icon.Filter,"1 2 3","각인 분리"),(Icon.Eye,"M","악마의 눈"),
        (Icon.Pump,"Q","압력 1  /  일반 +2"),(Icon.Chain,"R","역류 장치"),(Icon.Ticket,"P","하루 납부")
    };

    void Notebook()
    {
        Panel("검수 수첩",Trial.Files[run.File]);
        if(Button(920,184,157,manual?"구슬 · 장비":"조작과 규칙")) manual=!manual;
        if(manual)
        {
            for(int i=0;i<bindings.Length;i++)
            {
                var b=bindings[i];
                float x=640+(i%3-1)*248,y=305+i/3*62;
                Box(x,y,238,54,Shadow);
                Mark(b.icon,x-96,y,23,Amber);
                Key(x-49,y,b.key);
                Say(x+49,y,b.label,15,Cream);
            }
            Say(640,481,Trial.Rules[run.File]+"      /      검정 3회 누적 시 집행"+(run.File==4?"":"      /      정화 2장"),16,Amber);
        }
        else
        {
            for(int i=0;i<8;i++)
            {
                float x=463+354*(i/4),y=294+40*(i%4);
                Marble((Trial.Kind)i,x-151,y,25);
                Say(x-94,y,Trial.Names[i],16,Cream);
                Say(x+56,y,run.File==3 && i==(int)Trial.Kind.Red?"×20 · 검정 +2":Trial.Effects[i],15,Amber);
            }
            for(int i=0;i<run.Tools.Count;i++)
            {
                float x=370+i*180;
                Mark(ToolIcon[(int)run.Tools[i]],x-58,466,22,Mint);
                Say(x+16,466,Trial.ToolNames[(int)run.Tools[i]],15,Mint);
            }
            Say(640,498,$"기본금  {run.Unit:N0}    /    승압  ×{1<<run.Level}    /    최고 정산  {run.Peak:N0}",16,Cream);
        }
        if(Button(497,545,240,"돌아가기   Esc")) {help=false; if(roaming) SetCursor();}
        if(Button(781,545,240,"게임 종료")) Application.Quit();
    }
}
