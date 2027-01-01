using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Read the scene's clocks, not the three most recent viewer messages.
    // This also cancels contact effects on a reset, rescue or gift cut.
    float shedAt=-100;
    public void BoardContacts(Hud ui,Nicholas santa){
        if(Theme=="moon"){
            ui.ClearContacts();
            ui.weather=new Hud.Weather{
                bolt=MoonAge(11),gust=-1,hail=-1,sneeze=-1,
                blast=-1,staticArc=-1,surge=-1
            };
            return;
        }
        float Phase(int id,float start){
            if(start<0)return -10;
            var act=WinterAct.Get(id);
            return time-start>=act.length?-10:act.Local(time-start);
        }
        var f=new Hud.Weather {
            bolt=Phase(11,prankTimes[4]),gust=Phase(12,prankTimes[5]),
            magnet=Phase(36,magnetAt),sneeze=Phase(37,prankTimes[7]),
            blast=time-crackerAt-.22f,launch=Phase(7,prankTimes[0])
        };
        float winter=winterId<0?-10:Phase(winterId,winterStart);
        f.hail=winterId==30?winter:-10;
        f.staticArc=winterId==33?winter:-10;
        f.surge=winterId==32?winter:-10;
        float snowTime=time-taps[1];
        if(f.sneeze>=1.06f && prankTimes[7]>taps[1] && shedAt<prankTimes[7] ||
           f.gust>=.08f && prankTimes[5]>taps[1] && shedAt<prankTimes[5])shedAt=time;
        if(taps[1]>=0){
            float thaw=SmoothStep(1,0,(snowTime-9)/6);
            float slip=shedAt>=taps[1]?SmoothStep(1,0,(time-shedAt)/.35f):1;
            f.powder=SmoothStep(0,1,snowTime/2.2f)*thaw*slip;
        }
        ui.weather=f;
        // Transfer actual projected intersections to short, damped knocks.
        // No contact tests when no tall props are in play.
        bool test=prankTimes[9]>=0 || prankTimes[0]>=0 || winterId==34;
        if(!test){ui.ClearContacts();return;}
        ui.BeginContacts();
        if(prankTimes[9]>=0){
            foreach(var box in boxes)if(box.gameObject.activeSelf)
                ui.Touch(cam.WorldToViewportPoint(box.position),.20f);
            foreach(var box in avalancheBoxes)if(box&&box.gameObject.activeSelf)
                ui.Touch(cam.WorldToViewportPoint(box.position),.13f);
        }
        if(prankTimes[0]>=0)ui.Touch(cam.WorldToViewportPoint(santa.HatTop),.08f);
        if(winterId==34&&carton.gameObject.activeSelf)
            ui.Touch(cam.WorldToViewportPoint(carton.position),.44f);
        ui.EndContacts(time);
    }
}

sealed partial class Hud {
    public struct Weather {
        public float hail,bolt,gust,magnet,sneeze,powder,staticArc,surge,blast,launch;
    }
    public Weather weather;
    readonly float[] knocks={-100,-100,-100};
    readonly Vector2[] hitsAt=new Vector2[3];
    int touching,previous;
    public void BeginContacts(){touching=0;}
    public void ClearContacts(){
        previous=touching=0;
        for(int i=0;i<3;i++)knocks[i]=-100;
    }
    public void Touch(Vector3 uv,float radius){
        if(uv.z<=0)return;
        float px=(uv.x-.5f)*w/.8f,py=((1-uv.y)*1920-96)/.8f;
        float extra=radius*430;
        for(int k=0;k<3;k++){
            float dx=px-(k==0?0:k==1?-1:1)*(land?350:296);
            float dy=py-(k==0?140:171);
            float extent=(k==0?98:85)+extra;
            if(dx*dx+dy*dy>extent*extent)continue;
            touching|=1<<k;
            if((previous&(1<<k))==0)hitsAt[k]=new Vector2(-dx,-dy).normalized;
        }
    }
    public void EndContacts(float now){
        for(int k=0;k<3;k++)if(((touching&~previous)&(1<<k))!=0&&now-knocks[k]>.31f)knocks[k]=now;
        previous=touching;
    }

    // Relative plaque coordinates before the common HUD scale.
    static float RingDown(float t,float frequency,float drag)=>t<0||t>1.2f?0:Sin(frequency*t)*Exp(-drag*t);
    static float Envelope(float t,float start,float peak,float hold,float end)=>
        SmoothStep(0,1,InverseLerp(start,peak,t))*SmoothStep(1,0,InverseLerp(hold,end,t));
    static float Side(int k)=>k==0?0:k==1?-1:1;
    static float ZapAge(float t,int k){
        float hit=WinterAct.ZapContact(t);
        // Final fork strikes the centre first, then travels to both sides.
        float delay=hit==WinterAct.ZapLast?Abs(Side(k)):1+(hit==WinterAct.ZapSecond?-1:1)*Side(k);
        return t-hit+.09f-.046f*delay;
    }
    static float PelletAge(float t,int k,int pass)=>t-(pass==0?.175f+.187f*(1+Side(k)):.93f+.201f*(1-Side(k)));
    Vector3 LunarMotion(int k){
        // Only the radar actually sweeps this high.
        float t=weather.bolt-.137f*(1+Side(k))-.231f;
        return t<0?Vector3.zero:new Vector3(0,-6*RingDown(t,41,17),0);
    }
    Vector3 PlaqueMotion(int k){
        var f=weather;
        float side=Side(k);
        var force=Vector3.zero;
        if(f.gust>=0){
            float t=f.gust-.058f*(side+1);
            float sail=Envelope(t,0,.155f,.665f,.876f);
            float sway=sail*(1+.20f*Sin(19*t)+.09f*Cos(33*t))-RingDown(t-.81f,19,6.4f)*.63f;
            force+=new Vector3(64*sway,19*sway*sway,-12*sway);
        }
        if(f.hail>=0)for(int j=0;j<2;j++){
            float u=PelletAge(f.hail,k,j);
            float swing=RingDown(u,43,8.9f)*(j==0?1:-1);
            force+=new Vector3(-7*swing,-27*RingDown(u,47,12),11*swing);
        }
        if(f.magnet>=0){
            float t=f.magnet;
            float pull=Envelope(t,.095f,.41f,1.17f,1.29f)-.42f*RingDown(t-1.26f,26,8);
            float dx=24*Nicholas.MagnetSwing(t)-side*12+2.4f*Sin(46*t);
            force+=new Vector3(dx,-(side==0?57:21)+2*Sin(40*t),side*6+2*Cos(28*t))*pull;
        }
        // The spring sends his head and boots through the gap left of
        // centre. The nearest pair parts and springs back on the descent.
        if(f.launch>=0){
            float u=Envelope(f.launch,.30f,.404f,.588f,.74f)-.24f*RingDown(f.launch-.703f,30,11);
            force+=(k==1?new Vector3(-107,137,-10):k==0?new Vector3(93,102,9):new Vector3(94,20,4))*u;
        }
        float a=f.sneeze-1.06f-.053f*Abs(side);
        float kick=RingDown(a,17,5.8f);
        force+=new Vector3(18*side,side==0?57:34,9*side)*kick;
        float h=ZapAge(f.bolt,k);
        if(h>0&&h<.36f){
            float v=Exp(-6*h);
            force+=new Vector3(9*Cos(h*112),12*Sin(h*129),10*Cos(h*95+k))*v;
        }
        float bump=RingDown(clock-knocks[k],22,6.9f);
        force+=new Vector3(25*hitsAt[k].x,-37*hitsAt[k].y,-8*hitsAt[k].x)*bump;
        float wave=RingDown(f.surge-.58f-.042f*Abs(side),17,6);
        force+=new Vector3(side*11,26,side*6)*wave;
        return force;
    }

    // Cap with a blue undersurface, bead-like drips and a lit snowy lip.
    readonly Texture2D snowLip=Tex(222,76,(u,v)=>{
        float x=u*2-1;
        float height=.95f-.56f*x*x+.033f*Cos(x*20)+.016f*Sin(x*33);
        float edge=.51f-.37f*x*x+.046f*Cos(x*16)-.23f*Exp(-890*(x+.41f)*(x+.41f))-.14f*Exp(-530*(x-.62f)*(x-.62f));
        var c=Color.Lerp(new Color(.28f,.54f,.86f),Color.white,SmoothStep(0,1,(v-edge)*3.8f));
        return Tint(c,Clamp01(Min(Min(height-v,v-edge),1-Abs(x))*52));
    });
    readonly Texture2D pellet=Tex(64,64,(u,v)=>{
        float x=2*u-1,y=2*v-1;
        float a=Atan2(y,x),r=Sqrt(x*x+y*y);
        float z=.9f+.044f*Cos(5*a)+.036f*Sin(7*a)-r;
        var c=Color.Lerp(new Color(.26f,.61f,.91f),Color.white,.57f+.36f*y-.19f*x+.11f*Sin(6*a)+.22f*Cos(19*z));
        return Tint(c,Clamp01(26*z));
    });
    Color PlaqueFinish(int k,float x,float y,float d){
        var f=weather;
        float zap=ZapAge(f.bolt,k);
        float charge=Envelope(f.staticArc,.24f,.32f,.38f,.56f)+Envelope(f.staticArc,1.01f,1.09f,1.19f,1.38f);
        float reflected=Envelope(f.blast,-.015f,.031f,.08f,.32f);
        if(reflected>0)Stamp(aura,x,y+d*.52f,264,Tint(Amber,reflected*.86f));
        if(charge>0)Stamp(aura,x,y+d*.35f,d*1.96f,Tint(Lilac,.76f*charge));
        if(f.magnet>=0){
            float pull=Envelope(f.magnet,.12f,.39f,1.19f,1.35f);
            Stamp(aura,x-Side(k)*39,y+d*.4f,193,Tint(k==1?Rose:Ice,.82f*pull));
        }
        if(f.bolt<0)return Color.white;
        if(zap>=0&&zap<.32f)Stamp(aura,x,y,d*2.8f,Tint(Ice,Clamp01(1.4f-4*zap)));
        float soot=Envelope(f.bolt,.166f,.35f,.922f,1.267f);
        if(soot>.02f)for(int j=0;j<5;j++){
            float u=Repeat(f.bolt*1.96f+j*.233f,1);
            float sx=x+Sin(k+j*7+u*4)*26+d*(j%2==0?-.28f:.29f);
            Stamp(aura,sx,y-.33f*d-143*u,63+87*u,Tint(new Color(.03f,.043f,.085f),.9f*soot*(1-u)));
        }
        return Color.Lerp(Color.white,new Color(.13f,.12f,.17f),soot*.94f);
    }
    void PlaqueContact(int k,float x,float y,float d){
        var f=weather;
        float top=y-d*.5f;
        if(f.powder>.001f){
            float level=f.powder;
            float drop=(1-level)*11;
            Picture(snowLip,Box(x,k==0?29+drop:top+5+drop,k==0?106:143,42*level),Tint(Color.white,Min(1,level*4)));
            Picture(snowLip,Box(x-(k==0?119:94),y-(k==0?64:73),95,21*level),Tint(Color.white,Min(1,level*4)));
        }
        float u=f.sneeze>=1.06f?f.sneeze-1.06f:f.gust-.08f;
        if(u>=0&&u<.42f)for(int j=0;j<10;j++){
            float dx=f.gust>=0?321+22*j:104*Side(k)+254*Sin(73*j+k);
            Stamp(pellet,x+42*Cos(17*j)+dx*u,top-(153+j*21)*u+1080*u*u,
                (6+j%3*4)*(1-u/.42f),Tint(Color.white,.83f));
        }
        if(f.hail>=0)for(int j=0;j<2;j++){
            float h=PelletAge(f.hail,k,j);
            if(h<-.178f||h>.29f)continue;
            float side=j==0?1:-1;
            float px=x+side*.31f*d,py=y-.38f*d;
            if(h<0){
                float t=Clamp01(1+h/.178f);
                float sy=py-15-300*(1-t*t);
                Picture(aura,Box(px,sy-20,35,118),Tint(Ice,.86f));
                Stamp(pellet,px,sy,35,Color.white);
            }else{
                Stamp(flare,px,py,172,Tint(Color.white,Clamp01(1-11*h)));
                for(int n=0;n<8;n++){
                    float r=h*(205+29*n);
                    Stamp(pellet,px+Cos(n*2.4f)*r,py-Abs(Sin(n*2.4f))*r+1480*h*h,
                        (10+n%4*2)*(1-h/.29f),Tint(Color.white,1-h/.29f));
                }
            }
        }
        float age=ZapAge(f.bolt,k);
        float current=age>=0?Envelope(age,-.01f,.01f,.132f,.28f):0;
        if(current>0){
            float radius=d*.464f;
            int seed=FloorToInt(age*30)+31*k;
            Vector2 p=new Vector2(x-radius,y);
            // Branch around the portrait, leaving the name and face legible.
            for(int j=1;j<=22;j++){
                float t=PI+j*(2*PI/22);
                float r=radius+9*Sin(j*46+seed*3);
                var q=new Vector2(x+Cos(t)*r,y+Sin(t)*r);
                SparkLine(p,q,current);p=q;
                if(j%5==1)Stamp(flare,p.x,p.y,116,Tint(Color.white,current));
            }
            if(k!=0){
                p=new Vector2(x-Side(k)*radius,y);
                float span=(land?350:296)-radius-93;
                for(int j=1;j<=8;j++){
                    var q=new Vector2(x-Side(k)*(radius+span*j/8),y-31*j/8f+Sin(j*21+seed)*15);
                    SparkLine(p,q,current);p=q;
                }
            }
        }
    }
    void SparkLine(Vector2 a,Vector2 b,float alpha){
        var save=GUI.matrix;
        var mid=(a+b)*.5f;
        float angle=Atan2(b.y-a.y,b.x-a.x)*Rad2Deg;
        GUI.matrix*=Matrix4x4.TRS(mid,Quaternion.Euler(0,0,angle),Vector3.one);
        float length=(a-b).magnitude;
        Picture(Texture2D.whiteTexture,Box(0,0,length+6,12),Tint(new Color(.22f,.55f,1),.43f*alpha));
        Picture(Texture2D.whiteTexture,Box(0,0,length+3,4.1f),Tint(Color.white,alpha));
        GUI.matrix=save;
    }
}
}
