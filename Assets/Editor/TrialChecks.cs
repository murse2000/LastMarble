using System;

public static class TrialChecks
{
    static void Check(bool value,string why)
    {
        if(!value) throw new Exception(why);
    }

    public static void Run()
    {
        // 기획의 8연속 예시와 검정 소멸, 재추첨, 3회 집행을 실제 난수 순서로 검사한다.
        var t=new Trial(0,993390);
        foreach(long expected in new long[]{100,200,400,2000,10000,100000,50000000})
        {
            int id=t.Draw();
            Check(!t.Balls[id].Black && t.Pending==expected,"배율 순서");
            Check(t.Chain[t.Chain.Count-1].cash==t.Pending,"표시 금액");
        }
        Check(t.Balls[t.Draw()].Black,"검정 누락");
        t.Bust();
        Check(t.Pending==0 && t.Paid==0 && t.Scars==1 && t.Springs==4,"미정산 소멸");
        t=new Trial(0,36);
        for(int i=1;i<=3;i++)
        {
            t.Draw();
            t.Bust();
            Check(t.Scars==i && t.Playing==(i!=3),"기록과 집행");
        }
        Check(t.Draw()<0 && t.Status==Trial.State.Failed,"집행 후 입력");
        t=new Trial(0,31618);
        t.Draw(); t.Draw(); t.Draw(); t.Bank();
        t.Draw(); t.Draw(); t.Bust();
        Check(t.Paid==1000 && t.Scars==1 && t.Springs==3,"정산금 보존");
        t.Pay(); t.Pay(); t.Continue();
        Check(t.Tickets==3 && t.Purchase(Trial.Tool.Eye) && !t.Purchase(Trial.Tool.Eye),"배급기");
        t.LeaveShop();
        Check(t.Day==2 && t.Scars==1 && t.Springs==5 && t.Toggle(0) && t.Black==1,"일자와 분리");
        t.Mirror();
        var next=t.Preview(0);
        Check(t.Balls[t.Draw()].Kind==next,"예고 일치");
        t=new Trial(0,993390);
        t.Tools.Add(Trial.Tool.Return);
        for(int i=0;i<6;i++) t.Draw();
        Check(t.Black==2 && t.ReturnBall() && t.Pending==10000 && t.Black==1 && !t.ReturnBall(),"역류 복원");
        t=new Trial(0,993390);
        t.Tools.Add(Trial.Tool.Circuit);
        t.Tools.Add(Trial.Tool.Motor);
        t.Draw(); t.Draw(); t.Draw();
        Check(t.Pending==1800,"회로와 모터");
        t=new Trial(0,993390);
        t.Tools.Add(Trial.Tool.Contract);
        t.Tools.Add(Trial.Tool.Harvest);
        Check(t.Trade() && !t.Trade(),"인터폰 중복");
        t.Draw();
        Check(t.Pending==400,"기록 배율");
        t.Bank();
        Check(t.Clean() && !t.Clean() && t.Scars==0 && t.Tickets==1,"정화");
        int wins=0;
        for(int seed=0;seed<3000;seed++)
        {
            t=new Trial(0,seed);
            for(int i=0;i<500 && t.Status!=Trial.State.Failed && t.Status!=Trial.State.Released;i++)
            {
                Act(t);
                Check(t.Balls.Count<=Trial.Capacity && t.Springs>=0 && t.Tickets>=0 && t.Pending<=Trial.MaxCash,"범위 초과");
            }
            if(t.Status==Trial.State.Released) { wins++; Check(t.Day==7 && t.Met,"납부 누락"); }
            else Check(t.Status==Trial.State.Failed,"진행 정지");
        }
        Check(wins>0 && wins<3000,"승패 경로");
    }

    public static void Act(Trial t)
    {
        if(t.Status==Trial.State.Cleared) t.Continue();
        else if(t.CanShop)
        {
            if(t.Scars>=1) t.Clean();
            foreach(var tool in new[]{Trial.Tool.Motor,Trial.Tool.Eye,Trial.Tool.Circuit,Trial.Tool.Crusher,Trial.Tool.Contract,Trial.Tool.Return})
                if(t.Stock.Contains(tool)) t.Purchase(tool);
            while(t.Upgrade()) {}
            if(t.Scars>0)t.Clean();
            t.LeaveShop();
        }
        else if(t.Met && !t.Active) t.Pay();
        else if(!t.Active || t.Paid+t.Pending<t.Goal)
        {
            if(!t.Active && t.FilterCount>0 && t.Black>2) t.Toggle(0);
            if(t.CanPurge) t.Valve(true);
            if(t.Active && t.Tray.Count>=2 && t.CanMirror) t.Mirror();
            if(t.Known>0 && t.Preview(0)==Trial.Kind.Death && t.Active)
            {
                if(t.CanBoost) t.Valve(false);
                else { t.Bank();return; }
            }
            if(t.Active && (t.Remaining==t.Black || t.Springs>0 && t.Pending*3>=t.Goal-t.Paid)) t.Bank();
            else
            {
                int id=t.Draw();
                if(id<0)throw new Exception("추첨 실패");
                if(t.Balls[id].Black) t.Bust();
            }
        }
        else t.Bank();
    }
}
