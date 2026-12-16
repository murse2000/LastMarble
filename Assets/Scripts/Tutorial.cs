using UnityEngine;

public sealed partial class Inspection
{
    const string TutorialKey="ransomTutorialCompleted";
    // 연습용 순서만 고정한다. 일반 → 황금 → 증폭, 정산 후 일반 → 사망.
    const int PracticeSeed=31618;
    Trial realRun;
    bool Training => realRun!=null;
    enum Lesson { Desk, Draw, Gold, Blue, Save, Again, Risk, Pay, Reward, Buy, Continue, Filter, Boost, Preview, Ready }
    Lesson lesson;

    void StartTraining()
    {
        realRun=run;
        run=new Trial(0,PracticeSeed);
        lesson=Lesson.Desk;
        page=Page.Play;
        machine.Arrange(run,true);
        Roam();
    }

    void FinishTraining()
    {
        PlayerPrefs.SetInt(TutorialKey,1);
        run=realRun;
        realRun=null;
        seconds=distance=messageUntil=0;
        machine.Arrange(run,true);
        Begin();
    }

    KeyCode LessonKey => lesson switch {
        Lesson.Desk=>KeyCode.E,
        Lesson.Draw or Lesson.Again or Lesson.Risk or Lesson.Gold or Lesson.Blue=>KeyCode.Space,
        Lesson.Boost=>KeyCode.Q,
        Lesson.Filter=>KeyCode.Alpha1,
        Lesson.Pay=>KeyCode.P,
        Lesson.Preview=>KeyCode.M,
        _=>KeyCode.Return
    };

    void PracticeAction()
    {
        if(busy) return;
        switch(lesson)
        {
            case Lesson.Desk:
                if(near!=Spot.Desk) return;
                Sit();
                machine.Clack();
                break;
            case Lesson.Draw:
            case Lesson.Again:
            case Lesson.Risk:
            case Lesson.Gold:
            case Lesson.Blue:
                Draw();
                break;
            case Lesson.Save: Bank(); break;
            case Lesson.Pay: Pay(); break;
            case Lesson.Preview: Mirror(); break;
            case Lesson.Boost: Valve(false); break;
            case Lesson.Reward:
            case Lesson.Continue: Next(); break;
            case Lesson.Buy:
                if(!run.Purchase(Trial.Tool.Eye)) return;
                machine.Ring();
                break;
            case Lesson.Filter: Filter(0); break;
            case Lesson.Ready: FinishTraining(); return;
        }
        messageUntil=0;
        lesson++;
    }

    static readonly (Icon icon,string action,Icon result,string effect)[] instructions={
        (Icon.Draw,"추첨기 착석",Icon.Mouse,"WASD   /   마우스"),
        (Icon.Draw,"첫 추첨",Icon.Spring,"목표 1,000   ·   5기회"),
        (Icon.Chain,"연속 추첨",Icon.White,"일반   +100"),
        (Icon.Chain,"한 번 더",Icon.Bolt,"황금  ×5   →   500"),
        (Icon.Shield,"1,000 정산",Icon.Check,"증폭  ×2   ·   목표 도달"),
        (Icon.Draw,"초과 도전",Icon.Ticket,"150%부터 추가 배급"),
        (Icon.Warning,"위험 감수",Icon.Black,"검정  →  미정산 소멸"),
        (Icon.Shield,"몸값 납부",Icon.Warning,"기록 1 / 3  ·  정산금 보존"),
        (Icon.Cabinet,"배급기 열기",Icon.Ticket,"배급권  +3"),
        (Icon.Eye,"악마의 눈 구매",Icon.Ticket,"배급권  -3"),
        (Icon.Check,"다음 날",Icon.Warning,"사망 기록 유지"),
        (Icon.Filter,"원형 분리",Icon.Black,"황금 · 검정 동시 제외"),
        (Icon.Pump,"일반구 +2",Icon.Warning,"남은 구슬 재혼합"),
        (Icon.Eye,"악마의 눈",Icon.Draw,"다음 두 알 공개"),
        (Icon.Check,"연습 완료",Icon.Door,"7일 납부   →   해방")
    };

    void PracticeHud()
    {
        if(busy) return;
        var step=instructions[(int)lesson];
        int count=instructions.Length;
        Box(640,53,706,76,Dark,6);
        for(int j=0;j<count;j++) Box(318+j*46,23,41,3,j<=(int)lesson?Amber:Tint,0);
        Say(351,57,$"실습   {(int)lesson+1:00}/{count}",15,Amber);
        Mark(step.icon,438,58,30,Amber);
        Say(535,57,lesson==Lesson.Desk && near!=Spot.Desk?"추첨기로 이동":step.action,19,Cream);
        Box(625,58,1,32,Tint);
        Mark(step.result,657,58,24,step.result==Icon.Warning || step.result==Icon.Black?Coral:Mint);
        Say(785,57,step.effect,16,Cream);
        Key(945,58,LessonKey==KeyCode.Alpha1?"1":LessonKey==KeyCode.Return?"Enter":LessonKey.ToString(),true);
        if(lesson==Lesson.Ready)
        {
            if(Button(640,215,224,"실전 시작    Enter",true,true)) PracticeAction();
            return;
        }
        if(Button(1110,42,163,"건너뛰기   Tab")) { FinishTraining(); return; }
        if(lesson==Lesson.Desk) { RoamHud(); return; }

        Rect target;
        if(lesson==Lesson.Reward) target=new Rect(484,469,312,42);
        else if(lesson==Lesson.Buy) target=Card(run.Stock.IndexOf(Trial.Tool.Eye));
        else if(lesson==Lesson.Pay) target=new Rect(841,95,164,42);
        else if(lesson==Lesson.Preview) target=new Rect(143,24,150,42);
        else if(lesson==Lesson.Continue) target=new Rect(470,599,340,42);
        else if(lesson==Lesson.Boost)
        {
            var p=Point(.57f,.933f,-.735f);
            target=new Rect(p.x-39,p.y-32,78,64);
        }
        else if(lesson==Lesson.Filter)
        {
            var p=Point(.507f,1.091f,-.312f);
            target=new Rect(p.x-46,p.y-68,92,123);
        }
        else if(LessonKey==KeyCode.Space)
        {
            var p=Point(-.87f,.99f,-.576f);
            target=new Rect(p.x-67,p.y-44,134,94);
        }
        else
        {
            var p=Point(-.565f,.99f,-.576f);
            target=new Rect(p.x-58,p.y-43,116,91);
        }
        float pad=4+1.5f*Mathf.Sin(Time.time*4);
        GUI.DrawTexture(new Rect(target.x-pad,target.y-pad,target.width+pad*2,target.height+pad*2),
            Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Amber,3,9);
        if(GUI.Button(target,GUIContent.none,GUIStyle.none)) PracticeAction();
    }
}
