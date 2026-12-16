using System;
using System.Collections.Generic;
using System.Linq;

public sealed class Trial
{
    public enum Kind { White, Blue, Green, Gold, Copy, Red, Diamond, Death }
    public enum Tool { Eye, Plating, Circuit, Calculator, Return, Magnet, Contract, Motor, Crusher, Harvest }
    public enum State { Play, Cleared, Reward, Failed, Released }
    public readonly struct Ball
    {
        public readonly Kind Kind;
        public readonly int Mark;
        public Ball(Kind kind,int mark=0) { Kind=kind; Mark=mark; }
        public bool Black => Kind==Kind.Death;
    }

    public static readonly string[] Files={"047   몸값","021   역류","036   교대 근무","052   과부하","000   검수관"};
    public static readonly string[] Rules={"표준 계약","시작 기록 1개 · 배급권 3장","홀수일 밸브 봉쇄","폭주 ×20 · 검정 2개 추가","시작 기록 1개 · 정화 불가"};
    public static readonly string[] Names={"일반","증폭","성장","황금","복제","폭주","다이아","사망"};
    public static readonly string[] Effects={"+기본금","×2","일반구 가치 +50","×5","직전 효과 반복","×10 · 검정 +1","구슬 배율 제곱","미정산 소멸 · 기록 +1"};
    public static readonly string[] Colors={"F4E2C3","268BFF","38CA79","FFB619","BE65FF","F5261A","8EFFFF","141318"};
    public static readonly string[] ToolNames={"악마의 눈","황금 도금기","복제 회로","고장 난 계산기","역류 장치","낡은 자석","피 묻은 계약서","불안정한 모터","고철 압축기","공포 수확기"};
    public static readonly string[] Descriptions={
        "다음 2알 공개 · 하루 1회","일반구 20% 황금 변환","세 번째 효과 한 번 더","정산 시 10% 확률로 ×10",
        "직전 구슬 반환 · 하루 1회","시작 검정 -1 · 최소 1","사망 기록 1개당 ×4","연속 추첨마다 ×1.5","잔여 5알 이하 ×5","사망 기록 2개일 때 ×10"
    };
    public static readonly int[] Prices={3,2,4,2,3,4,3,4,3,3};
    static readonly long[] Goals={1000,5000,25000,150000,1000000,10000000,100000000};
    public const int Capacity=20, Slots=4;
    public const long MaxCash=999999999999L;
    readonly Random rng;
    readonly List<int> order=new();
    readonly List<int> sequence=new();
    public readonly List<Ball> Balls=new();
    public readonly List<int> Tray=new();
    public readonly List<Tool> Tools=new();
    public readonly List<Tool> Stock=new();
    public readonly List<(string label,long cash)> Chain=new();
    public readonly int File;
    public State Status { get; private set; }
    public int Stage { get; private set; }
    public int Tickets { get; private set; }
    public int Award { get; private set; }
    public int Scars { get; private set; }
    public int Pressure { get; private set; }
    public int Springs { get; private set; }
    public int Draws { get; private set; }
    public int Filters { get; private set; }
    public int Known { get; private set; }
    public int Level { get; private set; }
    public int Growth { get; private set; }
    public long Paid { get; private set; }
    public long Peak { get; private set; }
    public long LastBank { get; private set; }
    public long Basis { get; private set; }
    public decimal Mult { get; private set; }=1;
    public bool FanUsed { get; private set; }
    public bool Boosted { get; private set; }
    public bool Purged { get; private set; }
    bool seen,returned,traded;
    Kind last;
    (long basis,decimal mult,int growth,Kind last,int count) prior;
    public int Day => Stage+1;
    public long Goal => Goals[Stage];
    public bool Final => Stage==Goals.Length-1;
    public bool Met => Paid>=Goal;
    public int Remaining => order.Count;
    public int Black => order.Count(i=>Balls[i].Black);
    public bool Active => Tray.Count>0;
    public bool Playing => Status==State.Play;
    public bool CanShop => Status==State.Reward;
    public bool ShoppingInCell { get; private set; }
    public bool CanDraw => Playing && Remaining>0 && (Active || Springs>0);
    public bool CanCharge => Playing && !FanUsed && Pressure<4 && !(File==2 && Day%2==1);
    public bool CanBoost => CanDraw && !Boosted && Pressure>=1;
    public bool CanPurge => CanDraw && !Purged && Pressure>=2 && Black>1;
    public bool CanMirror => CanDraw && !seen && Tools.Contains(Tool.Eye);
    public bool CanReturn => Playing && Active && !returned && prior.count>0 && Tools.Contains(Tool.Return);
    public bool CanClean => File!=4 && Scars>0 && Tickets>=2 && (CanShop || Playing && !Active);
    public int FilterCount => Math.Min(3,Stage);
    public int Rate => (int)Math.Pow(3,Stage);
    public int Unit => (100+50*Growth)*Rate;
    public decimal Factor => Math.Min(MaxCash,Mult*Bonus);
    public long Pending => Active?Cash(Factor):0;
    public Kind Preview(int i) => Balls[order[i]].Kind;
    public bool Excluded(int i) => Balls[i].Mark!=0 && (Filters&(1<<(Balls[i].Mark-1)))!=0;
    public bool InPlay(int i) => order.Contains(i) || Tray.Contains(i) || Excluded(i);

    public Trial(int file,int seed)
    {
        File=file;
        rng=new Random(seed);
        Scars=file==1 || file==4?1:0;
        Tickets=file==1?3:0;
        StartDay();
    }

    void StartDay()
    {
        Status=State.Play;
        Stock.Clear();
        Springs=5;
        Pressure=File==2 && Day%2==1?0:2;
        FanUsed=seen=returned=traded=false;
        Paid=Award=0;
        ResetDrum();
    }

    void ResetDrum()
    {
        Purged=Boosted=false;
        Filters=Known=0;
        Basis=0;
        Mult=1;
        last=Kind.White;
        prior=default;
        Tray.Clear();
        Balls.Clear();
        for(int i=0;i<2;i++)
            Balls.Add(new Ball(Tools.Contains(Tool.Plating) && rng.Next(5)==0?Kind.Gold:Kind.White));
        Balls.Add(new Ball(Kind.Blue));
        Balls.Add(new Ball(Kind.Blue));
        Balls.Add(new Ball(Kind.Green));
        Balls.Add(new Ball(Kind.Gold,1));
        Balls.Add(new Ball(Kind.Copy));
        Balls.Add(new Ball(Kind.Red,2));
        Balls.Add(new Ball(Kind.Diamond,3));
        int danger=1+Math.Min(2,(Stage+1)/2);
        if(Tools.Contains(Tool.Magnet) && danger>1) danger--;
        for(int i=0;i<danger;i++) Balls.Add(new Ball(Kind.Death,i==2 && Stage%2==0?3:i));
        order.Clear();
        for(int i=0;i<Balls.Count;i++) order.Add(i);
        Shuffle();
        sequence.Clear();
        sequence.AddRange(order);
    }

    void Shuffle()
    {
        Known=0;
        for(int i=order.Count-1;i>0;i--)
        {
            int j=rng.Next(i+1);
            (order[i],order[j])=(order[j],order[i]);
        }
    }

    public bool FilterLocked => Active || prior.count>0 || Boosted || Purged;
    public bool Toggle(int index)
    {
        if(!Playing || FilterLocked || index<0 || index>=FilterCount) return false;
        Filters^=1<<index;
        order.Clear();
        foreach(int id in sequence) if(!Excluded(id)) order.Add(id);
        return true;
    }

    public bool Charge()
    {
        if(!CanCharge) return false;
        FanUsed=true;
        Pressure++;
        return true;
    }

    public void FindTicket() => Tickets++;

    public bool Trade()
    {
        if(traded || !Playing || Active || Scars>=2) return false;
        traded=true;
        Scars++;
        Tickets+=3;
        return true;
    }

    void Add(Kind kind)
    {
        order.Add(Balls.Count);
        Balls.Add(new Ball(kind));
    }

    public bool Valve(bool purge)
    {
        if(purge?!CanPurge:!CanBoost) return false;
        if(purge)
        {
            order.Remove(order.First(i=>Balls[i].Black));
            Purged=true;
            Pressure-=2;
        }
        else
        {
            Add(Kind.White);
            Add(Kind.White);
            Boosted=true;
            Pressure--;
        }
        prior=default;
        Shuffle();
        return true;
    }

    public void Mirror()
    {
        if(!CanMirror) return;
        Known=Math.Min(2,Remaining);
        seen=true;
    }

    public bool ReturnBall()
    {
        if(!CanReturn) return false;
        returned=true;
        order.RemoveAll(i=>i>=prior.count);
        Balls.RemoveRange(prior.count,Balls.Count-prior.count);
        order.Add(Tray[Tray.Count-1]);
        Tray.RemoveAt(Tray.Count-1);
        if(!Active) Springs++;
        Basis=prior.basis;
        Mult=prior.mult;
        Growth=prior.growth;
        last=prior.last;
        Shuffle();
        return true;
    }

    // 구슬 배율만 제곱한다. 장비는 매번 현재 조건으로 한 번씩 재계산한다.
    decimal Bonus
    {
        get
        {
            decimal factor=1<<Level;
            foreach(var tool in Tools) factor*=Mod(tool);
            return factor;
        }
    }

    decimal Mod(Tool tool)
    {
        switch(tool)
        {
            case Tool.Contract: return 1<<(2*Scars);
            case Tool.Harvest: return Scars==2?10:1;
            case Tool.Crusher: return Remaining<=5?5:1;
            case Tool.Motor:
                decimal motor=1;
                for(int i=1;i<Tray.Count;i++) motor*=1.5m;
                return motor;
            default: return 1;
        }
    }

    long Cash(decimal factor) => (long)Math.Min(MaxCash,Math.Max(Basis,Unit)*Math.Min(MaxCash,factor));

    void Apply(Kind kind,string source)
    {
        switch(kind)
        {
            case Kind.White: Basis+=Unit; break;
            case Kind.Green: Growth++; break;
            case Kind.Blue: Mult*=2; break;
            case Kind.Gold: Mult*=5; break;
            case Kind.Red:
                Mult*=File==3?20:10;
                Add(Kind.Death);
                if(File==3) Add(Kind.Death);
                Shuffle();
                break;
            case Kind.Diamond: Mult*=Mult; break;
        }
        Mult=Math.Min(MaxCash,Mult);
        Chain.Add((source+Names[(int)kind],Cash(Mult)));
    }

    public int Draw()
    {
        if(!CanDraw) return -1;
        if(!Active) Springs--;
        Draws++;
        int id=order[0];
        order.RemoveAt(0);
        Known=Math.Max(0,Known-1);
        Tray.Add(id);
        Chain.Clear();
        if(Balls[id].Black) return id;
        prior=(Basis,Mult,Growth,last,Balls.Count);
        bool copy=Balls[id].Kind==Kind.Copy;
        if(!copy) last=Balls[id].Kind;
        Apply(last,copy?"복제 · ":"");
        if(Tray.Count==3 && Tools.Contains(Tool.Circuit)) Apply(last,"회로 · ");
        decimal factor=Mult*(1<<Level);
        if(Level!=0) Chain.Add(("배전반 ×"+(1<<Level),Cash(factor)));
        foreach(var tool in Tools)
        {
            decimal mod=Mod(tool);
            if(mod<=1) continue;
            factor*=mod;
            Chain.Add((ToolNames[(int)tool]+" ×"+mod.ToString("0.##"),Cash(factor)));
        }
        return id;
    }

    // 실제 검은 구슬이 배출된 후에만 기록과 통을 변경한다.
    public void Bust()
    {
        if(!Playing || !Active || !Balls[Tray[Tray.Count-1]].Black) return;
        Scars++;
        EndTurn();
    }

    public void Bank()
    {
        if(!Playing || !Active || Balls[Tray[Tray.Count-1]].Black) return;
        LastBank=Pending;
        if(Tools.Contains(Tool.Calculator) && rng.Next(10)==0)
            LastBank=Math.Min(MaxCash,LastBank*10);
        Peak=Math.Max(Peak,LastBank);
        Paid+=LastBank;
        EndTurn();
    }

    void EndTurn()
    {
        ResetDrum();
        if(Scars>=3 || Springs==0 && !Met) Status=State.Failed;
        else if(Springs==0) Pay();
    }

    public int Reward => Paid>=Goal*10?10:Paid>=Goal*5?7:Paid>=Goal*2?5:Paid*2>=Goal*3?4:Met?3:0;

    public void Pay()
    {
        if(!Playing || Active || !Met) return;
        Award=Reward;
        Tickets+=Award;
        Status=State.Cleared;
    }

    public void Continue()
    {
        if(Status!=State.Cleared) return;
        if(Final) { Status=State.Released; return; }
        OpenShop();
    }

    public void OpenShop()
    {
        if(Active || !(Playing || Status==State.Cleared && !Final)) return;
        ShoppingInCell=Playing;
        Status=State.Reward;
        if(Stock.Count==0) Restock();
    }

    void Restock()
    {
        Stock.Clear();
        while(Stock.Count<5)
        {
            var tool=(Tool)rng.Next(Prices.Length);
            if(!Stock.Contains(tool) && !Tools.Contains(tool)) Stock.Add(tool);
        }
    }

    public bool Reroll()
    {
        if(!CanShop || Tickets<1) return false;
        Tickets--;
        Restock();
        return true;
    }

    public bool Purchase(Tool tool)
    {
        if(!CanShop || Tools.Count>=Slots || !Stock.Contains(tool) || Tools.Contains(tool)) return false;
        int price=Prices[(int)tool];
        if(Tickets<price) return false;
        Tickets-=price;
        Tools.Add(tool);
        return true;
    }

    public bool Remove(int slot)
    {
        if(!CanShop || slot<0 || slot>=Tools.Count) return false;
        Tools.RemoveAt(slot);
        return true;
    }

    public bool Clean()
    {
        if(!CanClean) return false;
        Scars--;
        Tickets-=2;
        return true;
    }

    public bool Upgrade()
    {
        if(!(CanShop || Playing && !Active) || Tickets<3 || Level>=6) return false;
        Tickets-=3;
        Level++;
        return true;
    }

    public void LeaveShop()
    {
        if(!CanShop) return;
        if(ShoppingInCell)
        {
            ShoppingInCell=false;
            Status=State.Play;
            return;
        }
        Stage++;
        StartDay();
    }

    public bool OpenAll(bool hasPlan)
    {
        if(Status!=State.Released || (!hasPlan && Tickets<3)) return false;
        if(!hasPlan) Tickets-=3;
        return true;
    }
}
