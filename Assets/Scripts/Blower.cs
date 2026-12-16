using UnityEngine;

// 둥근 통과 같은 질량의 구슬을 고정 시간 간격으로 적분한다. 추첨 순서는 Trial이 결정한다.
public sealed class Blower
{
    const float Step=1f/120f, Diameter=.114f, Radius=.269f, Floor=1.16f, Lid=1.597f;
    readonly Transform[] balls;
    readonly Vector3[] velocity;
    readonly bool[] inside;
    readonly System.Random random=new();
    readonly AudioClip air, impact;
    readonly AudioSource sound;
    readonly Vector3 outlet=new(0,1.16f,-.243f);
    Vector3 destination, capture;
    int chosen;
    float elapsed, fraction, nextHit;
    public bool Running { get; private set; }
    public int Ejected { get; private set; }

    public Blower(Transform[] balls,AudioSource sound,AudioClip impact)
    {
        this.balls=balls;
        this.impact=impact;
        this.sound=sound;
        velocity=new Vector3[balls.Length];
        inside=new bool[balls.Length];
        // 시작할 때만 짧게 압력이 차고 구슬 소리가 들리도록 잦아든다.
        const int rate=44100;
        var samples=new float[(int)(rate*.55f)];
        float low=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate;
            low=Mathf.Lerp(low,Noise(),.024f);
            float envelope=Mathf.SmoothStep(0,1,t/.07f)*Mathf.SmoothStep(1,0,t/.55f);
            samples[i]=envelope*(low+.055f*Mathf.Sin(2*Mathf.PI*t*(108-32*t)));
        }
        air=AudioClip.Create("압력 충전",samples.Length,1,rate,false);
        air.SetData(samples,0);
    }

    float Noise() => (float)random.NextDouble()*2-1;

    public void Start(int id,Vector3 tray,Vector3[] ready)
    {
        elapsed=fraction=nextHit=0;
        Ejected=0;
        chosen=id;
        destination=tray;
        Running=true;
        for (int i=0;i<balls.Length;i++)
        {
            var p=ready[i];
            inside[i]=balls[i].gameObject.activeSelf && p.x<.37f && p.z>-.3f;
            if(!inside[i]) continue;
            balls[i].position=p;
            velocity[i]=new Vector3(Noise()*1.7f,2.6f+.75f*Noise(),Noise()*1.7f);
        }
        sound.PlayOneShot(air,.22f);
    }

    public void Tick(float dt)
    {
        if(!Running) return;
        fraction+=dt;
        while(fraction>=Step)
        {
            fraction-=Step;
            elapsed+=Step;
            Integrate();
        }
        if(elapsed<1.2f) return;
        if(inside[chosen])
        {
            inside[chosen]=false;
            capture=balls[chosen].position;
            Ejected++;
        }
        var winner=balls[chosen];
        float t=elapsed-1.2f;
        if(t<.29f) winner.position=Vector3.Lerp(capture,outlet,Mathf.SmoothStep(0,1,t/.29f));
        else if(t<.49f)
            winner.position=Vector3.Lerp(outlet,new Vector3(0,1.095f,-.419f),(t-.29f)/.2f);
        else
        {
            float a=Mathf.Clamp01((t-.49f)/.34f);
            winner.position=Vector3.Lerp(new Vector3(0,1.095f,-.419f),destination,a)+Vector3.up*(.049f*Mathf.Sin(a*Mathf.PI));
        }
        if(t>=.83f) Running=false;
    }

    void Integrate()
    {
        float jet=Mathf.Clamp01((1.42f-elapsed)*4);
        for(int i=0;i<balls.Length;i++)
        {
            if(!inside[i]) continue;
            var p=balls[i].position;
            Vector3 spin=new(-p.z,0,p.x);
            float lift=30-73*(p.y-Floor)+13*Mathf.Sin(elapsed*19+i*4);
            Vector3 gust=new(Noise()*79,lift+Noise()*86,Noise()*79);
            velocity[i]+=Step*(Vector3.down*9.81f+(spin*77+gust)*jet-velocity[i]*2.6f);
            velocity[i]=Vector3.ClampMagnitude(velocity[i],3.65f);
            balls[i].position=p+velocity[i]*Step;
        }
        for(int pass=0;pass<3;pass++)
        for(int i=0;i<balls.Length;i++)
        {
            if(!inside[i]) continue;
            var p=balls[i].position;
            for(int j=0;j<i;j++)
            {
                if(!inside[j]) continue;
                Vector3 delta=p-balls[j].position;
                float len=delta.magnitude;
                if(len>=Diameter || len<.00001f) continue;
                Vector3 n=delta/len;
                Vector3 push=n*((Diameter-len)*.5f);
                p+=push;
                balls[j].position-=push;
                float approach=Vector3.Dot(velocity[i]-velocity[j],n);
                if(approach<0)
                {
                    velocity[i]-=n*(.90f*approach);
                    velocity[j]+=n*(.90f*approach);
                    Rattle(-approach);
                }
            }
            Vector3 radial=new(p.x,0,p.z);
            if(radial.magnitude>Radius)
            {
                p-=radial.normalized*(radial.magnitude-Radius);
                Reflect(i,-radial.normalized);
            }
            // 중앙 송풍 노즐과 상하 덮개의 충돌면
            if(p.y>1.405f && radial.magnitude<.13f)
            {
                if(p.y<1.44f){p.y=1.405f;Reflect(i,Vector3.down);}
                else {p+=radial.normalized*(.13f-radial.magnitude); Reflect(i,radial.normalized);}
            }
            if(p.y<Floor){p.y=Floor;Reflect(i,Vector3.up);}
            if(p.y>Lid){p.y=Lid;Reflect(i,Vector3.down);}
            balls[i].position=p;
        }
    }

    void Reflect(int i,Vector3 normal)
    {
        float speed=-Vector3.Dot(velocity[i],normal);
        if(speed<=0) return;
        velocity[i]+=normal*(speed*(elapsed<1.35f?1.84f:1.27f));
        Rattle(speed);
    }

    void Rattle(float speed)
    {
        if(elapsed<nextHit || speed<.85f) return;
        nextHit=elapsed+.044f+.015f*Noise();
        sound.PlayOneShot(impact,Mathf.Min(.32f,speed*.093f));
    }
}
