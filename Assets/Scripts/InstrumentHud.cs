using UnityEngine;

public sealed partial class Inspection
{
    static readonly Color Brass = new(.88f,.67f,.37f);
    static readonly Color Shadow = new(.013f,.018f,.022f,.92f);
    static readonly Color Dim = new(.53f,.57f,.52f);
    static readonly Color Coral=new(1,.39f,.28f);
    enum Icon { Mirror, Battery, Twin, Spring, Porcelain, Magnet, Pump, Relay, Lamp, Fan, Radio, Cabinet, Door, Bolt, Ticket, Lock, Eye, Clock, Check, Fail, Arrow, Filter, Book, Draw, Shield, Warning, Chain, Bed, Sound, Mouse, White, Black }
    Texture2D atlas;
    void Mark(Icon icon,float x,float y,float size,Color color)
    {
        int id=(int)icon;
        GUI.color=color;
        GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size/2,size,size),
            atlas,new Rect(id%8*.125f,.75f-id/8*.25f,.125f,.25f));
        GUI.color=Color.white;
    }

    void Stat(Icon icon,float x,float y,string value,Color color)
    {
        Mark(icon,x-32,y,23,color);
        Say(x+16,y,value,18,color,72);
    }

    void Box(float x,float y,float w,float h,Color c,float radius=3)
    {
        GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    }

    void Key(float x,float y,string text,bool lit=false)
    {
        float w=Mathf.Max(26,11+text.Length*8);
        Box(x,y+2,w,25,Shadow);
        Box(x,y,w,24,lit?Amber:Cream);
        Box(x,y,w-2,22,lit?Brass:Shadow);
        Say(x,y-1,text,14,lit?Dark:Cream);
    }

    void Corners()
    {
        Box(76,44,91,38,Shadow,5);
        Mark(Icon.Ticket,56,44,27,Brass);
        Say(96,43,run.Tickets.ToString("00"),19,Cream);
        if(Training) return;
        var book=new Rect(1151,25,98,38);
        bool hover=book.Contains(Event.current.mousePosition);
        Box(book.center.x,44,98,38,Shadow);
        Mark(Icon.Book,1176,44,23,hover?Amber:Cream);
        Key(1217,44,"Esc",hover);
        if(GUI.Button(book,GUIContent.none,GUIStyle.none)) help=true;
        if(Time.time<messageUntil)
        {
            float age=2-(messageUntil-Time.time);
            float y=(roaming?44:119)-12*Mathf.Exp(-age*13);
            Color color=notice==Icon.Fail || notice==Icon.Warning?Coral:notice==Icon.Lock?Dim:Mint;
            float w=message.Length*16+82;
            Box(640,y,w,44,Shadow);
            Box(641-w/2,y,3,30,color,0);
            Mark(notice,665-w/2,y,25,color);
            Say(658,y-1,message,18,color);
        }
    }

    void RoamHud()
    {
        Corners();
        bool focus=Cursor.lockState==CursorLockMode.Locked;
        Box(640,360,6,6,Shadow);
        Box(640,360,3,3,Cream);
        if(!focus) {Key(640,400,"CLICK"); return;}
        if(page==Page.Exit || near==Spot.None || (Training && near!=Spot.Desk)) return;
        string label=Labels[(int)near];
        float width=label.Length*17+92;
        Box(640,406,width,38,Shadow);
        Key(640-width*.5f+21,406,"E");
        Icon icon=near switch {Spot.Fan=>Icon.Fan,Spot.Radio=>Icon.Radio,Spot.Cabinet=>Icon.Cabinet,
            Spot.Panel=>Icon.Bolt,Spot.Drain=>Icon.Shield,Spot.Cot=>Icon.Bed,Spot.Door=>Icon.Door,_=>Icon.Draw};
        Mark(icon,640-width*.5f+54,406,23,Amber);
        Say(672,405,label,17,Cream);
    }

    void Controls()
    {
        Corners();
        string tip=null;
        Icon symbol=Icon.Filter;
        if(!Training)
        {
            var stand=new Rect(1027,25,112,38);
            Box(1083,44,112,38,Shadow);
            Key(1050,44,"E",stand.Contains(Event.current.mousePosition));
            Say(1099,43,"일어나기",15,Cream);
            if(GUI.Button(stand,GUIContent.none,GUIStyle.none)) {Roam();return;}
        }
        for(int i=0;i<run.FilterCount;i++)
        {
            float x=.507f+.228f*i;
            var p=Point(x,1.091f,-.312f);
            var hit=new Rect(p.x-46,p.y-68,92,123);
            bool locked=run.FilterLocked;
            bool on=(run.Filters&(1<<i))!=0;
            bool hover=hit.Contains(Event.current.mousePosition);
            var top=Point(x,1.799f,0);
            if(!locked) Key(top.x,top.y,(i+1).ToString(),on||hover);
            if(hover) { symbol=locked?Icon.Lock:Icon.Filter; tip=locked?"잠김":on?"복귀":"분리"; }
            if(!locked && GUI.Button(hit,GUIContent.none,GUIStyle.none)) {Filter(i);return;}
        }

        var draw=Point(-.87f,.99f,-.576f);
        var bank=Point(-.565f,.99f,-.576f);
        var spin=new Rect(draw.x-67,draw.y-44,134,94);
        var save=new Rect(bank.x-58,bank.y-43,116,91);
        bool full=run.Paid+run.Pending>=run.Goal;
        if(run.CanDraw && (!Training || LessonKey==KeyCode.Space))
        {
            Key(draw.x,draw.y,"Space",spin.Contains(Event.current.mousePosition));
            if(spin.Contains(Event.current.mousePosition))
            {
                symbol=run.Active?Icon.Chain:Icon.Spring;
                tip=run.Active?"연속 추첨":"-1";
            }
            if(GUI.Button(spin,GUIContent.none,GUIStyle.none)) {Draw();return;}
        }
        if(run.Active && (!Training || LessonKey==KeyCode.Return))
        {
            Key(bank.x,bank.y,"Enter",full||save.Contains(Event.current.mousePosition));
            if(save.Contains(Event.current.mousePosition)) { symbol=Icon.Shield; tip="정산  +"+run.Pending.ToString("N0"); }
            if(GUI.Button(save,GUIContent.none,GUIStyle.none)) {Bank();return;}
        }
        if(run.Met && !run.Active && (!Training || lesson==Lesson.Pay) && Button(923,Training?116:51,163,"납부   P   +"+run.Reward+"장",true,true)) Pay();
        if(run.Tools.Contains(Trial.Tool.Eye) && Button(218,45,150,"악마의 눈   M",run.CanMirror)) Mirror();
        if(run.Tools.Contains(Trial.Tool.Return) && Button(218,96,150,"역류   R",run.CanReturn)) ReturnBall();

        {
            var gauge=Point(.786f,.909f,-.723f);
            for(int j=0;j<4;j++)
                Box(gauge.x+(j-1.5f)*19,gauge.y,14,13,j<run.Pressure?Amber:Tint,2);
            int white=run.Remaining-run.Black;
            for(int j=0;j<2;j++)
            {
                bool purge=j==1;
                var p=Point(purge?1.01f:.57f,.933f,-.735f);
                bool active=purge?run.CanPurge:run.CanBoost;
                var hit=new Rect(p.x-35,p.y-29,70,58);
                bool hover=hit.Contains(Event.current.mousePosition);
                Say(p.x,p.y-2,purge?"-1":"+2",18,active?(purge?Cream:Dark):Dim);
                if(hover)
                {
                    float chance=purge?white*100f/Mathf.Max(1,run.Remaining-1):(white+2)*100f/(run.Remaining+2);
                    symbol=active?Icon.Pump:Icon.Lock;
                    tip=active?$"-{j+1}    생존  {white*100f/run.Remaining:0.#}%  →  {chance:0.#}%":"잠김";
                }
                if(active && GUI.Button(hit,GUIContent.none,GUIStyle.none)) {Valve(purge);return;}
            }
        }
        if(tip!=null && !Training)
        {
            float w=tip.Length*14+72;
            float x=Mathf.Clamp(Event.current.mousePosition.x,w/2+15,1265-w/2);
            float y=Event.current.mousePosition.y-64;
            Box(x,y,w,36,Shadow);
            Mark(symbol,x-w/2+22,y,21,Amber);
            Say(x+15,y-1,tip,16,Amber);
        }
    }

    void Title()
    {
        Fill(new Rect(71,177,59,3),Amber);
        Say(245,177,"석 방 관 리 국     /     "+Trial.Files[run.File].Substring(0,3),15,Brass);
        Say(265,248,"마지막 한 알",69,Cream);
        Say(247,313,"T H E    L A S T    M A R B L E",17,Brass);
        string[] labels={"계약 시작","튜토리얼","수감 기록","검수 수첩","게임 종료"};
        for(int i=0;i<labels.Length;i++)
        {
            float y=403+53*i;
            var hit=new Rect(70,y-23,267,46);
            bool hover=hit.Contains(Event.current.mousePosition);
            bool select=hover || i==0 && !new Rect(70,431,267,212).Contains(Event.current.mousePosition);
            if(select)
            {
                Fill(new Rect(70,y-15,3,30),Amber);
                Fill(new Rect(75,y-20,236,40),new Color(.52f,.4f,.24f,.13f));
            }
            Say(152,y,labels[i],22,select?Amber:Cream);
            if(i==0) Key(265,y,"Enter",hover);
            if(!GUI.Button(hit,GUIContent.none,GUIStyle.none)) continue;
            if(i==0) Begin();
            if(i==1) StartTraining();
            if(i==2) OpenFiles();
            if(i==3) help=true;
            if(i==4) Application.Quit();
        }
    }
}
