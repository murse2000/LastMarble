#if DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;
using System.Collections;

public sealed partial class Inspection
{
    IEnumerator Start()
    {
        if (Application.identifier!="com.lastmarble.check") yield break;
        Application.runInBackground=true;
        string folder=Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName,"Review");
        Directory.CreateDirectory(folder);
        void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
        run=new Trial(0,3);
        machine.Arrange(run,true);
        yield return new WaitForSeconds(.7f);
        Capture("Seat");
        var ballast=GameObject.Find("형광등 안정기").GetComponent<AudioSource>();
        bool bright=false,dim=false;
        float until=Time.time+14;
        while(Time.time<until && !(bright && dim))
        {
            yield return null;
            float tube=Shader.GetGlobalFloat("_Tube");
            float beacon=Shader.GetGlobalFloat("_Beacon");
            if(!bright && tube>.95f && beacon<.38f && ballast.volume>.035f)
            {
                bright=true;
                Capture("BeaconLow");
            }
            if(!dim && tube<.44f && ballast.volume<.018f)
            {
                dim=true;
                Capture("TubeLow");
            }
        }
        if(!bright || !dim || !ballast.isPlaying) throw new Exception("조명과 안정기 동기화 실패");
        yield return new WaitForSeconds(.3f);
        PlayerPrefs.DeleteKey(TutorialKey);
        Begin();
        if(!Training || !roaming) throw new Exception("최초 안내 누락");
        yield return new WaitForSeconds(.3f);
        Capture("TutorialDesk");
        yield return new WaitForSeconds(.25f);
        yaw=0;pitch=10;
        Move(Vector2.zero,0);
        Interact();
        if(roaming || lesson!=Lesson.Draw) throw new Exception("착석 실패");
        Time.timeScale=4;
        for(int step=1;step<instructions.Length;step++)
        {
            yield return new WaitForSeconds(.68f);
            if((int)lesson!=step) throw new Exception("실습 단계 오류");
            if(lesson==Lesson.Draw || lesson==Lesson.Pay || lesson==Lesson.Buy || lesson==Lesson.Reward || lesson==Lesson.Ready)
            {
                Capture("Tutorial"+lesson);
                yield return new WaitForSeconds(.36f);
            }
            if(lesson==Lesson.Save && run.Pending!=1000) throw new Exception("연속 추첨");
            if(lesson==Lesson.Pay && (run.Paid!=1000 || run.Scars!=1)) throw new Exception("검정 기록");
            if(lesson==Lesson.Reward && run.Tickets!=3) throw new Exception("정산");
            if(lesson==Lesson.Ready && (run.Known!=2 || !run.Boosted)) throw new Exception("구슬 예고");
            PracticeAction();
            while(busy) yield return null;
        }
        if(Training || !roaming || run.Draws!=0 || run.Tickets!=0 || run.Tools.Count!=0 || PlayerPrefs.GetInt(TutorialKey)!=1)
            throw new Exception("실습 종료 후 본편 초기화 실패");
        Time.timeScale=1;
        Sit();
        page=Page.Seat;
        Begin();
        if(Training) throw new Exception("튜토리얼 반복 실행");
        Sit();
        page=Page.Seat;
        StartTraining();
        if(!Training) throw new Exception("다시 보기 실패");
        FinishTraining();
        if(Training || !roaming || run.Paid!=0) throw new Exception("건너뛰기 실패");
        run.OpenShop();
        if(!run.ShoppingInCell || run.Stock.Count!=5) throw new Exception("방 안 배급기");
        var stock=run.Stock.ToArray();
        Next();
        run.OpenShop();
        if(run.Day!=1 || !run.Stock.TrueForAll(tool=>Array.IndexOf(stock,tool)>=0)) throw new Exception("배급기 재방문");
        Next();
        yield return new WaitForSeconds(.25f);
        Capture("Room");
        yield return new WaitForSeconds(.25f);
        for(int i=0;i<45;i++) Move(Vector2.left,.015f);
        for(int i=0;i<93;i++) Move(Vector2.up,.015f);
        yaw=-24;pitch=-18;
        Move(Vector2.zero,0);
        Interact();
        if(!run.FanUsed) throw new Exception("환풍기까지 이동 실패");
        yield return new WaitForSeconds(.35f);
        Capture("Fan");
        yield return new WaitForSeconds(.3f);
        yaw=0; pitch=10;
        for(int i=0;i<93;i++) Move(Vector2.down,.015f);
        for(int i=0;i<45;i++) Move(Vector2.right,.015f);
        for(int i=0;i<100;i++) Move(Vector2.up,.015f);
        if(body.transform.position.z>-.92f) throw new Exception("작업대 충돌 누락");
        for(int i=0;i<38;i++) Move(Vector2.down,.015f);
        yaw=0;pitch=10;
        Move(Vector2.zero,0);
        Interact();
        if(roaming) throw new Exception("조작 불가");

        yield return new WaitForSeconds(.3f);
        Capture("Play");
        yield return new WaitForSeconds(.2f);
        help=true;
        yield return null;
        Capture("Notebook");
        yield return new WaitForSeconds(.2f);
        help=false;
        yield return new WaitForSeconds(.25f);
        Time.timeScale=4;
        run=new Trial(0,993390);
        machine.Arrange(run,true);
        for(int j=0;j<8;j++)
        {
            Draw();
            if(j==6)
            {
                while(!rolling && busy) yield return null;
                if(!rolling) throw new Exception("잭팟 카운터 누락");
                yield return new WaitForSeconds(.63f);
                Capture("Payout");
            }
            while(busy) yield return null;
            if(machine.Air.Ejected!=1) throw new Exception("배출 수량");
            if(j==6)
            {
                if(run.Pending!=50000000) throw new Exception("다이아 배율");
                Capture("Jackpot");
                yield return new WaitForSeconds(.8f);
            }
        }
        if(run.Scars!=1 || run.Pending!=0) throw new Exception("기록 실패");
        run=new Trial(0,36);
        machine.Arrange(run,true);
        for(int j=0;j<3;j++)
        {
            Draw();
            while(!struck) yield return null;
            yield return new WaitForSeconds(j==2?1.62f:1.02f);
            Capture("Strike"+j);
            while(busy) yield return null;
        }
        if(run.Status!=Trial.State.Failed) throw new Exception("집행 실패");
        yield return new WaitForSeconds(.7f);
        Capture("Failure");
        yield return new WaitForSeconds(.5f);
        run=new Trial(0,2056);
        machine.Arrange(run,true);
        for(int steps=0;steps<250 && run.Status!=Trial.State.Released;steps++)
        {
            if(run.Status==Trial.State.Cleared) Next();
            else if(run.CanShop)
            {
                if(run.Stage==0) { Capture("Shop");yield return new WaitForSeconds(.7f); }
                run.Clean();
                foreach(var tool in new[]{Trial.Tool.Motor,Trial.Tool.Eye,Trial.Tool.Circuit,Trial.Tool.Crusher,Trial.Tool.Contract,Trial.Tool.Return})
                    if(run.Stock.Contains(tool)) run.Purchase(tool);
                while(run.Upgrade()) {}
                run.Clean();
                Next();
            }
            else if(!run.Playing) throw new Exception("탈출 경로 이탈");
            else if(run.Met && !run.Active) Pay();
            else if(run.Active && run.Pending+run.Paid>=run.Goal) Bank();
            else
            {
                if(!run.Active && run.FilterCount>0 && run.Black>2) Filter(0);
                if(run.CanPurge) Valve(true);
                if(run.Tray.Count>=2 && run.CanMirror) Mirror();
                bool danger=run.Known>0 && run.Preview(0)==Trial.Kind.Death && run.Active;
                if(danger && run.CanBoost) {Valve(false); danger=false;}
                if(danger || run.Active && (run.Remaining==run.Black || run.Springs>0 && run.Pending*3>=run.Goal-run.Paid)) Bank();
                else
                {
                    if(run.Final && !run.Active) { Capture("Final");yield return new WaitForSeconds(.5f); }
                    Draw();
                    while(busy) yield return null;
                }
            }
            yield return new WaitForSeconds(.21f);
        }
        if(run.Status!=Trial.State.Released || run.Paid<100000000) throw new Exception("석방 실패");
        Exit(true);
        yield return new WaitForSeconds(.6f);
        yaw=pitch=0;
        for(int i=0;i<52;i++) Move(Vector2.right,.015f);
        for(int i=0;i<365 && page==Page.Exit;i++)
        {
            Move(Vector2.up,.015f);
            if(i==100) Capture("Walk");
            if(i%5==0) yield return null;
        }
        if(ending!="해방") throw new Exception("결말 불일치");
        yield return new WaitForSeconds(1);
        Capture("End");
        yield return new WaitForSeconds(2);
        Application.Quit();
    }
}
#endif
