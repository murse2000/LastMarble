using UnityEngine;

public sealed partial class Inspection
{
    CharacterController body;
    float yaw,pitch;
    bool roaming, letter, drawer;
    enum Spot { None, Desk, Cot, Fan, Radio, Cabinet, Door, Panel, Drain }
    Spot near;
    static readonly string[] Labels={"","추첨기 조작","침대 위 쪽지","압력 충전","거래   기록 +1  /  배급권 +3","배급기 · 전실 도면","철문","승압 ×2   /   3장","기록 제거   /   2장"};
    static readonly Vector3[] Points={ Vector3.zero,new(0,1.3f,-.57f),new(-2,.63f,-1.23f),
        new(-1.96f,1.99f,1.94f),new(-.16f,1.52f,2.04f),new(1.92f,.99f,-1.27f),new(1.61f,1.42f,2.2f),new(2.19f,1.5f,.83f),new(-2.04f,.59f,.59f) };

    void PrepareCell()
    {
        body=new GameObject("047").AddComponent<CharacterController>();
        body.enabled=false;
        body.height=1.78f;
        body.center=Vector3.up*.89f;
        body.radius=.18f;
        body.skinWidth=.017f;
        body.stepOffset=.09f;
        void Block(string label,float x,float z,float w,float d,Transform parent=null)
        {
            var box=new GameObject(label).AddComponent<BoxCollider>();
            box.transform.SetParent(parent?parent:room,true);
            box.transform.position=new Vector3(x,1,z);
            box.size=new Vector3(w,2,d);
        }
        Block("작업대",0,-.15f,2.38f,1.27f);
        Block("침대",-2.04f,-1.13f,.89f,2.04f);
        Block("위생 설비",-2.15f,.59f,.67f,.56f);
        Block("서랍",2.21f,-1.27f,.6f,.87f);
        Block("서쪽 벽",-2.56f,0,.16f,5.2f);
        Block("동쪽 벽",2.56f,0,.16f,5.2f);
        Block("남쪽 벽",0,-2.55f,5.25f,.18f);
        Block("환풍기 벽",- .77f,2.21f,3.83f,.46f);
        Block("문틀",2.35f,2.19f,.55f,.43f);
        Block("문",1.61f,2.29f,1,.16f,room.Find("Door"));
        Block("복도 좌",.775f,5.65f,.23f,6.65f);
        Block("복도 우",2.446f,5.65f,.23f,6.65f);
    }

    void Roam()
    {
        roaming=true;
        yaw=0;
        pitch=10;
        body.transform.position=new Vector3(seat.x,0,seat.z+.09f);
        body.enabled=true;
        near=Spot.None;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    void Sit()
    {
        roaming=false;
        body.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        transform.SetPositionAndRotation(seat,Quaternion.Euler(10,0,0));
    }

    void Explore()
    {
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            if(!Input.GetMouseButtonDown(0)) return;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        yaw+=Input.GetAxis("Mouse X")*2.25f;
        pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2.25f,-77,77);
        Move(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Time.deltaTime);
        if(Input.GetKeyDown(KeyCode.E)) Interact();
    }

    void Move(Vector2 input,float time)
    {
        Vector3 delta=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(input.x,0,input.y),1);
        Vector3 start=body.transform.position;
        body.Move(delta*(2.08f*time));
        Vector3 foot=body.transform.position;
        distance+=Vector3.Distance(foot,start);
        transform.SetPositionAndRotation(foot+Vector3.up*(1.63f+.013f*Mathf.Sin(distance*9)),Quaternion.Euler(pitch,yaw,0));
        if(page==Page.Exit && foot.z>8.35f) { Finish(); return; }
        near=Spot.None;
        float best=.72f;
        for(int j=1;j<Points.Length;j++)
        {
            Vector3 v=Points[j]-transform.position;
            float score=Vector3.Dot(transform.forward,v.normalized);
            if(j==(int)Spot.Desk && (foot.z>-.85f || Mathf.Abs(foot.x)>1.26f)) continue;
            if(j!=(int)Spot.Desk && Mathf.Abs(foot.x)<1.19f && foot.z<-.8f && Points[j].z>0) continue;
            if(v.magnitude<1.92f && score>best) { best=score; near=(Spot)j; }
        }
    }

    void Interact()
    {
        if(Training) { PracticeAction(); return; }
        if(page==Page.Exit || near==Spot.None) return;
        machine.Clack();
        switch(near)
        {
            case Spot.Desk: Sit(); break;
            case Spot.Fan:
                if(run.Charge()) Notify(Icon.Pump,"압력  +1"); else Notify(Icon.Lock,"충전 소진");
                break;
            case Spot.Cot:
                if(!letter) { letter=true;run.FindTicket(); Notify(Icon.Ticket,"+1"); }
                else Notify(Icon.Book,"회수 완료");
                break;
            case Spot.Radio:
                if(run.Trade()) {machine.Arrange(run);machine.Strike(run.Scars);Notify(Icon.Ticket,"계약  +3");}
                else Notify(Icon.Lock,"거래 불가");
                break;
            case Spot.Cabinet:
                if(run.Active) { Notify(Icon.Lock,"정산 후 이용"); break; }
                if(run.Day>=3) drawer=true;
                run.OpenShop();
                Sit();
                break;
            case Spot.Panel:
                Notify(run.Upgrade()?Icon.Bolt:Icon.Lock,"승압   ×"+(1<<run.Level));
                break;
            case Spot.Drain:
                if(run.Clean()) {machine.Arrange(run); Notify(Icon.Shield,"기록  -1");}
                else Notify(Icon.Lock,"제거 불가");
                break;
            case Spot.Door:
                machine.Knock();
                Notify(Icon.Door,$"DAY  {run.Day} / 7    기록  {run.Scars} / 3");
                break;
        }
    }

}
