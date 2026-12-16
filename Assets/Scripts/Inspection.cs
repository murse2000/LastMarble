using System.Collections;
using UnityEngine;

public sealed partial class Inspection : MonoBehaviour
{
    public Transform room;
    public Shader finish;
    public Font font;
    enum Page { Seat, Play, Exit, End, Files }
    Page page, beforeFiles;
    Trial run;
    Mechanism machine;
    Camera lens;
    int unlocked, endings, chainStep=-1;
    long atRisk;
    float strikeTime, cascadeStart;
    decimal lastFactor;
    bool rolling;
    bool struck;
    bool help, all, busy, manual=true;
    float distance, messageUntil, seconds, clearedAt;
    string message, ending;
    Icon notice;
    readonly Vector3 seat = new(0,1.69f,-2.27f);
    static readonly string[] Accounts = {
        "밖으로 나왔다. 주머니 속에 다른 수감자의 심사 기록이 들어 있다.",
        "021의 기록  /  옆방의 수감자가 내 몫까지 지불했다.",
        "036의 기록  /  교대 시간마다 경비가 비운 자리에 검수 도장이 하나씩 늘어났다.",
        "052의 기록  /  세 번째 노크가 들릴 때마다 건너편 방에서 대답이 왔다. 아직 살아 있다.",
        "마지막 기록  /  심사를 기록하던 기계가 멈췄다. 이제 아무도 구슬을 뽑을 필요가 없다."
    };

    void Awake()
    {
        atlas=Resources.Load<Texture2D>("Instruments");
        lens=GetComponent<Camera>();
        lens.nearClipPlane=.025f;
        lens.farClipPlane=25;
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=new Color(.055f,.075f,.08f);
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=60;
        machine=new Mechanism(room,finish,gameObject);
        endings=PlayerPrefs.GetInt("endings");
        unlocked=Mathf.Clamp(PlayerPrefs.GetInt("unlocked"),0,4);
        PrepareCell();
        ResetRun(0);
    }

    void ResetRun(int file)
    {
        StopAllCoroutines();
        run=new Trial(file,System.Guid.NewGuid().GetHashCode());
        page=Page.Seat;
        Sit();
        letter=drawer=struck=rolling=false;
        chainStep=-1;
        all=busy=help=false;
        seconds=distance=messageUntil=0;
        machine.Arrange(run,true);
        transform.SetPositionAndRotation(seat,Quaternion.Euler(10,0,0));
        StartCoroutine(Knocks());
    }

    IEnumerator Knocks()
    {
        for(int i=1;i<=3;i++)
        {
            yield return new WaitForSeconds(.75f);
            for(int j=0;j<i;j++) { machine.Knock(); yield return new WaitForSeconds(.25f); }
        }
    }

    void Notify(Icon icon,string text)
    {
        notice=icon;
        message=text;
        messageUntil=Time.time+2;
    }

    void Update()
    {
        Shader.SetGlobalFloat("_TitleShade",page==Page.Seat?1:0);
        lens.fieldOfView=roaming?68:Mathf.Max(45,Mathf.Rad2Deg*2*Mathf.Atan(.738f/lens.aspect));
        machine.Tick(run,distance,all,page==Page.Exit || page==Page.End);
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if(help) help=false;
            else if(page==Page.Files) page=beforeFiles;
            else help=true;
            if(roaming) SetCursor();
            return;
        }
        if(help || page==Page.Files || page==Page.End) return;
        if(Training && !busy && Input.GetKeyDown(KeyCode.Tab)) { FinishTraining(); return; }
        if(page==Page.Play && !Training) seconds+=Time.deltaTime;
        if(roaming) { Explore(); return; }
        transform.SetPositionAndRotation(seat,Quaternion.Euler(10,0,0));
        if(page==Page.Seat)
        {
            transform.rotation=Quaternion.Euler(9,-16,0);
            if(Input.GetKeyDown(KeyCode.Return)) Begin();
            return;
        }
        if(struck && run.Scars>=2)
        {
            float t=Time.time-strikeTime;
            float move=Mathf.SmoothStep(0,1,(t-.21f)/.62f)*(run.Scars==3?1:Mathf.SmoothStep(1,0,(t-1.39f)/.58f));
            transform.position=Vector3.Lerp(seat,new Vector3(1.53f,1.61f,-1.78f),move);
            transform.rotation=Quaternion.Euler(10-9*move,5*move,0);
        }
        if(busy) return;
        if(Training)
        {
            if(Input.GetKeyDown(LessonKey)) PracticeAction();
            return;
        }
        if (run.Status==Trial.State.Play)
        {
            if(Input.GetKeyDown(KeyCode.E)) Roam();
            else if(Input.GetKeyDown(KeyCode.Space)) Draw();
            else if(Input.GetKeyDown(KeyCode.Return)) Bank();
            else if(Input.GetKeyDown(KeyCode.M)) Mirror();
            else if(Input.GetKeyDown(KeyCode.P)) Pay();
            else if(Input.GetKeyDown(KeyCode.R)) ReturnBall();
            else if(Input.GetKeyDown(KeyCode.Q)) Valve(false);
            else for(int i=0;i<3;i++)
                if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) Filter(i);
        }
    }

    void Begin()
    {
        if(run.File==0 && PlayerPrefs.GetInt(TutorialKey)==0) { StartTraining(); return; }
        page=Page.Play;
        Roam();
        PlayerPrefs.Save();
        machine.Clack();
    }

    void Filter(int index)
    {
        if(!run.Toggle(index)) return;
        machine.Clack();
        machine.Arrange(run);
    }

    void Mirror()
    {
        if(!run.CanMirror) return;
        run.Mirror();
        machine.Ring();
    }

    void ReturnBall()
    {
        if(!run.ReturnBall()) return;
        machine.Arrange(run);
        machine.Clack();
        Notify(Icon.Relay,"역류 · 재혼합");
    }

    void Draw()
    {
        if(busy || !run.CanDraw) return;
        int slot=run.Tray.Count;
        atRisk=run.Pending;
        lastFactor=run.Active?run.Factor:1;
        int id=run.Draw();
        busy=true;
        machine.Pull(id,slot,slot==0);
        messageUntil=0;
        StartCoroutine(ShowBall(id));
    }

    IEnumerator ShowBall(int id)
    {
        bool black=run.Balls[id].Black;
        while(machine.Air.Running) yield return null;
        machine.Result(black,run.Tray.Count);
        if(black)
        {
            struck=true;
            strikeTime=Time.time;
            run.Bust();
            machine.Strike(run.Scars);
            machine.Arrange(run);
            yield return new WaitForSeconds(.32f);
            machine.Knock();
            yield return new WaitForSeconds(.48f);
            machine.Knock();
            yield return new WaitForSeconds(run.Scars>=3?1.9f:run.Scars==2?1.25f:.58f);
            struck=false;
        }
        else
        {
            machine.Arrange(run);
            for(chainStep=0;chainStep<run.Chain.Count;chainStep++)
            {
                if(chainStep>0) machine.Result(false,chainStep+2);
                if(run.Factor>=5) machine.Surge(run.Factor>=100?.82f:.32f);
                yield return new WaitForSeconds(run.Chain.Count>1?.29f:.33f);
            }
            chainStep=-1;
            if(run.Factor>=100 && lastFactor<100 || run.Factor>=1000 && lastFactor<1000)
            {
                rolling=true;
                cascadeStart=Time.time;
                for(int i=0;i<4;i++)
                {
                    machine.Result(false,2+i);
                    yield return new WaitForSeconds(.095f);
                }
                machine.Ring();
                machine.Surge(1);
                yield return new WaitForSeconds(run.Factor>=1000?1.05f:.62f);
                rolling=false;
            }
        }
        if(!run.Playing) clearedAt=Time.time;
        busy=false;
    }

    void Bank()
    {
        if(busy || !run.Playing || !run.Active) return;
        long value=run.Pending;
        decimal factor=run.Factor;
        run.Bank();
        bool jackpot=run.LastBank>value || factor>=1000;
        string label=run.LastBank>value?"계산기 ×10":jackpot?"JACKPOT":"정산";
        Notify(Icon.Shield,$"{label}   +{run.LastBank:N0}");
        if(!run.Playing) clearedAt=Time.time;
        machine.Arrange(run);
        machine.Ring();
        if(jackpot) machine.Surge(1);
    }

    void Pay()
    {
        if(!run.Playing || run.Active || !run.Met) return;
        run.Pay();
        clearedAt=Time.time;
        machine.Ring();
    }

    void Next()
    {
        if(run.CanShop) run.LeaveShop(); else run.Continue();
        machine.Clack();
        messageUntil=0;
        if(run.Playing) machine.Arrange(run);
    }

    void SetCursor()
    {
        Cursor.lockState=help?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=help;
    }

    void Exit(bool release)
    {
        if(release && !run.OpenAll(drawer)) return;
        all=release;
        distance=0;
        page=Page.Exit;
        messageUntil=0;
        Roam();
        machine.Knock();
    }

    void Finish()
    {
        body.enabled=false;
        roaming=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        int result=all?2:run.Scars==0?1:0;
        endings|=1<<result;
        ending=new[]{"행운아","자유","해방"}[result];
        unlocked=Mathf.Max(unlocked,Mathf.Min(run.File+1,4));
        PlayerPrefs.SetInt("unlocked",unlocked);
        PlayerPrefs.SetInt("endings",endings);
        PlayerPrefs.Save();
        page=Page.End;
        machine.Ring();
    }
}
