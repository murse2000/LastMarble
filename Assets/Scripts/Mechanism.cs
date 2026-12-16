using UnityEngine;
using System.Collections.Generic;

public sealed class Mechanism
{
    readonly Transform[] marbles = new Transform[Trial.Capacity], records=new Transform[3], levers = new Transform[3], gates = new Transform[4];
    readonly Transform door, fan, crank, watcher;
    readonly MeshRenderer[] bulbs=new MeshRenderer[3];
    public readonly Blower Air;
    readonly Vector3 fanPivot;
    readonly AudioSource motor, ballast;
    readonly AudioClip sputter;
    readonly AudioClip[] streak={Tone(784,.32f,.04f),Tone(988,.38f,.03f),Tone(1175,.49f,.02f)};
    float nextRattle, nextDip=3.4f, dipStart=-1;
    readonly Vector3[] targets = new Vector3[Trial.Capacity];
    readonly Material[,] porcelain = new Material[8,4];
    readonly AudioSource sound;
    readonly AudioClip click, clink, thud, chime, knock;
    readonly Dictionary<string,Material> materials = new();
    readonly Shader shader;
    float crankTime, nextStep, threat, pulse, nextBeat;
    int marks;
    bool caught;
    public void Surge(float strength) => pulse=strength;

    public void Strike(int count)
    {
        threat=Time.time;
        caught=count>=3;
        dipStart=Time.time;
        nextDip=Time.time+Random.Range(6,13);
        sound.PlayOneShot(sputter,.34f);
    }


    public Mechanism(Transform room, Shader finish, GameObject seat)
    {
        shader = finish;
        door = room.Find("Door");
        watcher=room.Find("Watcher");
        fan = room.Find("Fan");
        crank = room.Find("Crank");
        for(int i=0;i<3;i++) levers[i]=room.Find("Lever"+i);
        for(int i=0;i<4;i++) gates[i]=room.Find("Gate"+i);
        foreach(var renderer in room.GetComponentsInChildren<MeshRenderer>())
        {
            var list = renderer.sharedMaterials;
            for(int i=0;i<list.Length;i++)
            {
                string key = list[i].name;
                if(renderer.name=="Watcher") key="Shadow";
                if(key=="Signal" && renderer.name=="Cell") key="Beacon";
                if(key=="Lamp" && (renderer.name=="Hood" || renderer.name=="Cell")) key="Tube";
                if (!materials.ContainsKey(key))
                {
                    string color = key switch {
                        "Oxide"=>"29615B","Iron"=>"514B47","Steel"=>"999B95","Brass"=>"B6824E",
                        "Trim"=>"F5C684","Wall"=>"768386","Paint"=>"27504E","Red"=>"9F241C",
                        "Glass"=>"B1BDAB","Screen"=>"071B12","Lamp"=>"FFEAB2","Signal" or "Beacon"=>"F22B14","Tube"=>"FFF1CE",
                        "Shadow"=>"030509","Ivory"=>"EFD7AC","Sky"=>"FFFBE7",_=>"171819"
                    };
                    int mode = key switch { "Glass"=>1,"Screen"=>2,"Lamp" or "Signal" or "Sky"=>3,"Tube"=>5,"Beacon"=>6,"Shadow"=>7,_=>0 };
                    materials[key]=Make(color,mode,key=="Brass" || key=="Trim" || key=="Steel" ? .87f : .24f);
                }
                list[i]=materials[key];
            }
            renderer.sharedMaterials=list;
        }
        for (int c=0;c<8;c++)
            for(int j=0;j<4;j++)
            {
                var mat = Make(Trial.Colors[c],4,0);
                mat.SetFloat("_Mark",j);
                porcelain[c,j]=mat;
            }
        for(int i=0;i<3;i++) bulbs[i]=room.Find("Pilot"+i).GetComponent<MeshRenderer>();
        marbles[0]=room.Find("Marble");
        for(int i=1;i<marbles.Length;i++) marbles[i]=Object.Instantiate(marbles[0],room);
        for(int i=0;i<3;i++)
        {
            records[i]=Object.Instantiate(marbles[0],room);
            records[i].GetComponent<Renderer>().sharedMaterial=porcelain[(int)Trial.Kind.Death,0];
        }
        sound=seat.AddComponent<AudioSource>();
        click=Tone(315,.11f,.55f);
        clink=Tone(1240,.28f,.18f);
        thud=Tone(72,.65f,.32f);
        chime=Tone(618,.8f,.025f);
        knock=Tone(128,.22f,.48f);
        var air=seat.AddComponent<AudioSource>();
        air.clip=Tone(50,2,.19f,true);
        air.loop=true;
        air.volume=.09f;
        air.Play();
        Air=new Blower(marbles,sound,clink);
        fanPivot=fan.position;
        motor=fan.gameObject.AddComponent<AudioSource>();
        motor.clip=Tone(69,2,.52f,true);
        motor.spatialBlend=1;
        motor.minDistance=.7f;
        motor.loop=true;
        motor.Play();
        ballast=new GameObject("형광등 안정기").AddComponent<AudioSource>();
        ballast.transform.SetParent(room);
        ballast.transform.position=new Vector3(0,1.85f,-.14f);
        ballast.spatialBlend=1;
        ballast.minDistance=1.4f;
        ballast.loop=true;
        ballast.clip=Tone(120,1,.015f,true);
        ballast.volume=.038f;
        ballast.Play();
        sputter=Starter();
    }

    static AudioClip Starter()
    {
        const int rate=44100;
        var data=new float[(int)(rate*.36f)];
        var rng=new System.Random(120);
        float noise=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate;
            noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.29f);
            float arc=Mathf.Pow(Mathf.Abs(Mathf.Sin(120*Mathf.PI*t)),8);
            float contact=Mathf.Exp(-65*t)+Mathf.Exp(-72*Mathf.Abs(t-.19f));
            data[i]=Mathf.Min(1,t*800)*Mathf.SmoothStep(1,0,t/.36f)*
                (noise*(.82f*contact+.44f*arc)+.13f*arc*Mathf.Sin(960*Mathf.PI*t));
        }
        var clip=AudioClip.Create("점등",data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }

    void Lighting()
    {
        float now=Time.time;
        if(now>=nextDip)
        {
            dipStart=now;
            nextDip=now+Random.Range(6f,13f);
            sound.PlayOneShot(sputter,Random.Range(.23f,.35f));
        }
        float t=now-dipStart;
        float dip=Mathf.SmoothStep(0,1,t/.065f)*Mathf.SmoothStep(1,0,(t-.12f)/.24f);
        float tube=caught?.06f:1-.69f*dip;
        pulse=Mathf.Max(0,pulse-Time.deltaTime*1.4f);
        Shader.SetGlobalFloat("_Surge",pulse);
        ballast.volume=.038f*tube;
        Shader.SetGlobalFloat("_Tube",tube);
        Shader.SetGlobalFloat("_Beacon",.72f+.40f*Mathf.Cos(now*(marks>=2?3.9f:1.94f)));
    }

    Material Make(string hex,int mode,float metal)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        var m = new Material(shader) {color=color};
        m.SetFloat("_Mode",mode);
        m.SetFloat("_Metal",metal);
        if(mode==1) { m.renderQueue=3000; m.SetInt("_Write",0); }
        return m;
    }

    static AudioClip Tone(int hz,float seconds,float noise,bool loop=false)
    {
        const int rate=44100;
        var data=new float[(int)(seconds*rate)];
        var rng=new System.Random(hz);
        float low=0;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate, phase=t*hz*2*Mathf.PI;
            low=Mathf.Lerp(low,(float)rng.NextDouble()*2-1,loop?.033f:.46f);
            float env=loop?1:Mathf.Min(t*900,1)*Mathf.Exp(-6*t/seconds);
            data[i]=env*(.28f*Mathf.Sin(phase)+.13f*Mathf.Sin(phase*(loop?2:2.47f))+noise*low);
        }
        var clip=AudioClip.Create("Mechanism "+hz,data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }

    public void Clack() => sound.PlayOneShot(click);
    public void Knock() => sound.PlayOneShot(knock);
    public void Ring() => sound.PlayOneShot(chime,.62f);
    public void Result(bool black,int chain)
    {
        sound.PlayOneShot(black?thud:clink);
        if(!black && chain>=2) sound.PlayOneShot(streak[Mathf.Min(chain-2,2)],.55f);
    }

    public void Arrange(Trial run,bool instant=false)
    {

        marks=run.Scars;
        caught=marks>=3;
        if(instant) { threat=-10; pulse=0; }
        for(int j=0;j<3;j++)
        {
            bulbs[j].sharedMaterial=materials[j<marks?"Signal":"Rubber"];
            var record=records[j];
            if(!record.gameObject.activeSelf || instant)
                record.position=new Vector3(.507f+.228f*j,instant?1.326f:1.616f,0);
            record.gameObject.SetActive(j<marks);
        }
        int middle=0;
        int[] tube=new int[3];
        for(int i=0;i<marbles.Length;i++)
        {
            var tr=marbles[i];
            tr.gameObject.SetActive(i<run.Balls.Count && run.InPlay(i));
            if(!tr.gameObject.activeSelf) continue;
            var b=run.Balls[i];
            tr.GetComponent<Renderer>().sharedMaterial=porcelain[(int)b.Kind,b.Mark];
            tr.localScale=Vector3.one;
            int tray=run.Tray.IndexOf(i);
            if (tray>=0) targets[i]=Tray(tray);
            else if(run.Excluded(i))
            {
                int column=b.Mark-1;
                int count=0;
                for(int k=0;k<run.Balls.Count;k++) if(run.Balls[k].Mark==b.Mark) count++;
                float size=Mathf.Min(.116f,.275f/count);
                tr.localScale=Vector3.one*(size/.116f);
                targets[i]=new Vector3(.507f+.228f*column,1.393f+size*(.5f+tube[column]++),0);
            }
            else
            {
                int j=middle++;
                int row=j<5?0:j<9?1:j<12?2:j<16?3:4;
                int offset=row==0?0:row==1?5:row==2?9:row==3?12:16;
                int length=Mathf.Min(row>=3?4:5-row,run.Remaining-offset);
                float x=(j-offset-(length-1)*.5f)*.115f;
                targets[i]=new Vector3(x,1.16f+(row>=3?row-3:row)*.101f,row>=3?.105f:-.106f+row*.028f);
            }
            if(instant || tr.position.y<.1f) tr.position=targets[i];
        }
        for(int j=0;j<3;j++)
            levers[j].localRotation=Quaternion.Euler((run.Filters&(1<<j))==0?0:-60,0,0);
        Shader.SetGlobalFloat("_PowerOn",run.Stage>0 ? 1f : .3f);
    }

    static Vector3 Tray(int slot)
    {
        return new Vector3(((slot+2)%5-2)*.116f,1.04f-.052f*(slot/5),-.537f-.11f*(slot/5));
    }

    public void Pull(int index,int slot,bool wind)
    {
        Air.Start(index,Tray(slot),targets);
        targets[index]=Tray(slot);
        if(wind) crankTime=.5f;
        Clack();
    }

    public void Tick(Trial run,float travel,bool releaseAll,bool opened)
    {
        float dt=Time.deltaTime;
        Lighting();
        for(int i=0;i<marks;i++)
        {
            var tr=records[i];
            tr.position=Vector3.MoveTowards(tr.position,new Vector3(.507f+.228f*i,1.326f,0),dt*1.5f);
        }
        float age=Time.time-threat;
        watcher.gameObject.SetActive(!opened && marks>=2);
        watcher.position=new Vector3((caught?1.61f:1.89f)+.04f*Mathf.Sin(Time.time*2),0,caught?Mathf.Lerp(2.63f,-.78f,Mathf.SmoothStep(0,1,age*.46f)):2.62f);
        if(!opened && marks>=2 && Time.time>nextBeat)
        {
            sound.PlayOneShot(thud,.22f);
            nextBeat=Time.time+1.38f;
        }
        Air.Tick(dt);
        if(!Air.Running)
            for(int i=0;i<run.Balls.Count;i++)
                marbles[i].position=Vector3.Lerp(marbles[i].position,targets[i],1-Mathf.Exp(-dt*13));
        crankTime=Mathf.Max(0,crankTime-dt);
        crank.localRotation=Quaternion.AngleAxis(-Mathf.Sin(crankTime*2*Mathf.PI)*33,Vector3.back);
        float speed=run.Stage>=2?1:.52f;
        float phase=Time.time*37;
        fan.Rotate(Vector3.forward,dt*(325+76*Mathf.Sin(phase*.23f))*speed,Space.World);
        fan.position=fanPivot+.006f*speed*new Vector3(Mathf.Sin(phase),Mathf.Cos(phase*1.6f),0);
        motor.volume=.42f*speed;
        motor.pitch=.74f+speed*.4f+Mathf.Sin(phase*.22f)*.06f;
        if(Time.time>nextRattle)
        {
            motor.PlayOneShot(click,.26f);
            nextRattle=Time.time+(.38f+.14f*Mathf.Sin(phase))/speed;
        }
        door.position=Vector3.Lerp(door.position,Vector3.left*(opened || caught?1.1f:marks>=2?.38f:0),1-Mathf.Exp(-dt*4));
        for(int i=0;i<4;i++)
            gates[i].position=Vector3.Lerp(gates[i].position,Vector3.up*(releaseAll && travel>i*.95f?2.4f:0),1-Mathf.Exp(-dt*3));
        if(travel==0) nextStep=0;
        if(travel>nextStep) { nextStep=travel+.68f; sound.PlayOneShot(knock,.42f); }
    }
}
