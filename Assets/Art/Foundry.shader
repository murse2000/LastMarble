Shader "Marble/Foundry"
{
 Properties {
    _Color("Tint",Color)=(1,1,1,1)
    _Metal("Metal",Float)=0
    _Mode("Surface",Float)=0
    _Mark("Mark",Float)=0
    _Write("Depth",Float)=1
 }
 SubShader {
   Pass {
    ZWrite [_Write]
    Blend SrcAlpha OneMinusSrcAlpha
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #include "UnityCG.cginc"
    struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; };
    v2f vert(appdata_base v) {
        v2f o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
        o.n=UnityObjectToWorldNormal(v.normal);
        return o;
    }
    float4 _Color;
    float _Metal, _Mode, _Mark, _PowerOn, _TitleShade, _Tube, _Beacon, _Surge;
    float hash(float3 p) {
        p=frac(p*.1031);
        p+=dot(p,p.yzx+33.33);
        return frac((p.x+p.y)*p.z);
    }
    float noise3(float3 p) {
        float3 q=floor(p), t=frac(p);
        t=t*t*(3.-2.*t);
        float4 a=float4(hash(q),hash(q+float3(1,0,0)),hash(q+float3(0,1,0)),hash(q+float3(1,1,0)));
        q.z+=1.;
        float4 b=float4(hash(q),hash(q+float3(1,0,0)),hash(q+float3(0,1,0)),hash(q+float3(1,1,0)));
        float4 c=lerp(a,b,t.z);
        float2 d=lerp(c.xz,c.yw,t.x);
        return lerp(d.x,d.y,t.y);
    }
    float4 frag(v2f i):SV_Target {
        float3 p=i.w, n=normalize(i.n), eye=normalize(_WorldSpaceCameraPos-p);
        float3 refl=reflect(-eye,n);
        float rim=pow(1-saturate(dot(n,eye)),3.);
        float3 light=float3(0,1.86,-.38)-p;
        float beam=1./(1.+dot(light,light)*1.55);
        float3 l=normalize(light);
        float3 warm=float3(1,.81,.57)*_Tube, cold=float3(.42,.68,.88)*(.8+.2*_Tube);
        float3 signLight=p-float3(2.32,1.98,2.14);
        float3 alarm=float3(1,.065,.025)*.083*_Beacon/(.024+dot(signLight,signLight));
        float shine=pow(saturate(dot(refl,l)),40.);
        float g=hash(floor(p*750));
        float3 c=_Color.rgb;
        float a=1;
        if (_Mode==1) {
            float x=abs(refl.x);
            float streak=exp(-abs(x-.78)*65.)+.55*exp(-abs(x-.85)*110.);
            c=lerp(float3(.19,.32,.34),float3(1,.9,.69),saturate(rim*2+streak+shine));
            a=.065+rim*.55+streak*.36+shine*.8+g*.025;
        } else if (_Mode==2) {
            c*=.84+.16*sin(p.y*680);
            c+=float3(.014,.045,.022)*(1-rim)+.015*g;
        } else if (_Mode==7) {
            c+=float3(.13,.04,.025)*rim;
        } else if (_Mode==6) {
            c=float3(1,.155,.075)*_Beacon*(1.2-.58*rim);
        } else if (_Mode==5) {
            c*=lerp(float3(.64,.76,.86),float3(1,1,1),_Tube)*_Tube*(1.15-.43*rim);
        } else if (_Mode==3) {
            c*=1.14-.48*rim;
            if(c.g<.5) c+=warm*(.13+.5*shine+.13*pow(saturate(refl.y),19.));
        } else if (_Mode==4) {
            float2 uv=float2(n.x,n.y-.15);
            float d=length(uv)-.35;
            if (_Mark==2) d=max(-uv.y-.23,abs(uv.x)*.866+.5*uv.y-.23);
            if (_Mark==3) d=max(abs(uv.x),abs(uv.y))-.31;
            if (_Mark>0 && n.z<-.5) c=lerp(c,c.r>.5 ? float3(.35,.15,.02) : float3(1,.68,.21),1-smoothstep(.037,.056,abs(d)));
            c*=.5+.55*saturate(dot(n,l))+.22*n.y;
            c+=warm*(shine+.17*pow(saturate(refl.y),12.))+cold*rim*.46;
            c+=smoothstep(.953,.977,dot(refl,normalize(float3(-.33,.78,-.56))))*float3(1,.93,.76);
        } else {
            float patina=noise3(p*6.)*.44+noise3(p*41.)*.42+g*.14;
            float wear=smoothstep(.64,.82,patina+.10*abs(n.x*n.y+n.y*n.z));
            c=lerp(c*(.64+patina*.71),float3(.5,.31,.173),wear*.72);
            float3 lit=cold*(.33+.24*n.y+.27*_PowerOn);
            lit+=warm*beam*(.46+1.48*saturate(dot(n,l)));
            lit+=alarm;
            float3 spec=(warm*(shine+pow(saturate(refl.y),16.)*.52)*beam+cold*rim*.38)*(.23+_Metal);
            c=c*lit+spec*(.24+patina);
            c+=g*.012;
            float3 glow=p-float3(0,1.86,-.14);
            glow.x=max(abs(glow.x)-.53,0.);
            c+=warm*.003/(.014+dot(glow,glow));
            if(p.z<.5 && p.y<1.01) {
                float2 q=float2(p.x,p.z+.55);
                float contact=min(length(q+float2(.87,0))-.12,length(q+float2(.565,0))-.094);
                c*=.54+.46*smoothstep(0,.064,contact);
            }
            c*=1-.29*exp(-abs(p.y-1.)*29.)*saturate(2.-abs(p.z)*2.);
        }
        c+=alarm*.1;
        c+=float3(1,.52,.12)*_Surge*beam*(.23+.8*rim+.4*shine);
        c*=lerp(.2,1,smoothstep(0,.3,_Tube));
        if (_Mode==7) c+=float3(.26,.071,.028)*rim;
        if(p.z>2.32 && _Mode!=7) c+=float3(.26,.08,.026)*saturate(1.-_Tube*4.);
        float dist=length(_WorldSpaceCameraPos-p);
        c=lerp(c,float3(.065,.102,.116),saturate((dist-3)*.047));
        c=lerp(c,float3(1,.968,.817),saturate((p.z-5.5)*.30)*saturate((_WorldSpaceCameraPos.z-1.0)*.27));
        float2 vignette=i.pos.xy/_ScreenParams.xy-.5;
        float corner=dot(vignette,vignette);
        c*=1-.98*corner;
        c=pow(max(c,0),1.12);
        c*=lerp(1,.10+.90*smoothstep(.17,.67,i.pos.x/_ScreenParams.x),_TitleShade);
        return float4(c,saturate(a));
    }
    ENDCG
   }
 }
}
