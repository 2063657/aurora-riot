using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
// Body, foley and world-space contacts share a normalized performance clock.
// A parabola has finite lift-off/impact speed, while a reach eases to a stop.
readonly struct LunaBeat {
    public readonly float t;
    public LunaBeat(float value){t=value;}
    public float E(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    public float B(float a,float b,float c,float d)=>E(a,b)*(1-E(c,d));
    public float A(float a,float b){float q=InverseLerp(a,b,t);return 4*q*(1-q);}
    public float R(float a,float b){float q=InverseLerp(a,b,t);return q*q;}
    public float Ring(float start,float rate=98,float drag=17){
        float p=Max(0,t-start);return Sin(rate*p)*Exp(-drag*p);
    }
}
sealed partial class Nicholas {
    public int LunarAct=-1;
    public float LunarAge;
    int lunarPose=-1;
    float lunarPoseStart;
    public void StartMoonPose(int id,float now){lunarPose=id;lunarPoseStart=now;}
    public void StopMoonChat(){lunarPose=-1;}

    // Local hand targets are measured from the pelvis. An optional world target
    // pins one glove to a handle even when the torso rotates away from it.
    struct LunarPose {
        public float x,y,z,bank,turn,flip,bend,twist,nod,look,tilt;
        public float sit,duck,stride,phase,flight,flail,shiver,stun,fear,soot,grit,wide;
        public Vector3 left,right,leftFoot,rightFoot,gripL,gripR;
        public float holdL,holdR;
        public void Hands(float spread,float height,float depth,float weight=1){
            left=Vector3.Lerp(left,new Vector3(-spread,height,depth),weight);
            right=Vector3.Lerp(right,new Vector3(spread,height,depth),weight);
        }
        public void Shield(float f){
            Hands(.32f,1.028f,-.474f,f);fear=Max(fear,f);
            left.y+=f*.093f;right.y-=f*.12f;
        }
        public void Stagger(float start,float end,LunaBeat b,float dir){
            float wobble=b.Ring(start,71,13)*(1-b.E(start,end));
            bank+=dir*31*wobble;tilt-=dir*19*wobble;
            duck+=.66f*Abs(wobble);flail+=Abs(wobble);
            stun=Max(stun,Abs(wobble));
        }
    }
    public void PerformMoon(float now,int tier,float rewardAge){
        if(HandStudio||Preview>=0)return;
        var p=new LunarPose{z=.065f,left=V(-.57f,.256f,-.345f),right=V(.57f,.256f,-.345f)};
        float u,w;
        if(LunarAct>=0){
            u=LunarAge;w=Beat(u,0,.045f,.925f,.998f);
            GiftPerformance(ref p,LunarAct,new LunaBeat(u));
        }else if(tier>0){
            bool group=tier!=1;
            u=group?(rewardAge-(tier==3?.75f:0))/7.62f:rewardAge/Applause.Single;
            if(u>=1)return;
            w=Beat(u,-.012f,.098f,.87f,1);
            ThankPerformance(ref p,group,new LunaBeat(u));
        }else{
            if(lunarPose<0)return;
            u=(now-lunarPoseStart)/LunarCue.BeatLength(lunarPose);
            if(u>=1){lunarPose=-1;return;}
            w=Beat(u,0,.065f,.894f,.997f);
            ChatPerformance(ref p,lunarPose,new LunaBeat(u));
        }
        if(w<=0)return;
        // Keep hips and independent feet grounded through every anticipation.
        var pelvis=joints["Pelvis"];
        float seated=Clamp01(p.sit),crouch=Clamp01(p.duck)*(1-seated),air=Clamp01(p.flight);
        float sway=Sin(16*now)*p.shiver,clutch=Sin(29*now+.7f)*p.shiver;
        var position=V(p.x,.826f+p.y-.139f*crouch-.482f*seated,p.z+.053f*seated);
        pelvis.position=Vector3.Lerp(pelvis.position,position,w);
        var basis=Quaternion.Euler(0,p.turn,0)*Quaternion.Euler(p.flip,0,p.bank);
        var spine=basis*Quaternion.Euler(p.bend-13*crouch+14*seated+3*clutch,p.twist,5*sway);
        var head=spine*Quaternion.Euler(p.nod-10*p.stun+6*sway,p.look,p.tilt-8*clutch);
        BlendJoint("Pelvis",basis,w);
        BlendJoint("Spine",Quaternion.Slerp(basis,spine,.57f),w);
        BlendJoint("Chest",spine,w);
        BlendJoint("Head",head,w);
        BlendJoint("Beard",head*Quaternion.Euler(16*air+9*sway,0,12*clutch),w);
        BlendJoint("Plume",head*Quaternion.Euler(0,0,13*Sin(19*now)*(p.shiver+air)),w);
        foreach(var arm in arms){
            int s=arm.s;
            float swing=Sin(p.phase)*s,step=Max(0,Cos(p.phase)*s);
            float flutter=Sin(19*now+.74f*s),kick=Sin(14*now)*s;
            var leg=V(s*(.311f+.091f*p.wide),-.664f+.139f*crouch,.005f);
            leg=Vector3.Lerp(leg,V(.366f*s,-.438f+.143f*kick,-.189f+.26f*kick),air);
            leg=Vector3.Lerp(leg,V(.42f*s,-.164f+.045f*flutter*p.shiver,-.54f),seated);
            leg+=V(0,.166f*step,.261f*swing)*p.stride+(s<0?p.leftFoot:p.rightFoot);
            arm.ankle=Vector3.Lerp(arm.ankle,basis*leg,w);
            arm.toe=Quaternion.Slerp(arm.toe,basis*Quaternion.Euler(48*seated+17*p.stride*swing-14*air,-s*8,0),w);
            Vector3 hand=s<0?p.left:p.right;
            hand+=V(.095f*s*step,Abs(swing)*.179f,-swing*.33f)*p.stride;
            hand=Vector3.Lerp(hand,V(s*(.869f+.18f*kick),.684f+.57f*flutter,-.254f+.157f*sway),p.flail);
            hand+=V(.053f*clutch,.077f*s*sway,0);
            Vector3 handWorld=Vector3.Lerp(pelvis.position+basis*hand,s<0?p.gripL:p.gripR,s<0?p.holdL:p.holdR);
            BlendJoint(arm.upper,spine,w);BlendJoint(arm.fore,spine,w);
            Reach(joints[arm.upper],joints[arm.fore],joints[arm.glove],handWorld,basis*V(s*.94f,-.84f,.27f),w);
            Vector3 axis=joints[arm.glove].position-joints[arm.fore].position;
            BlendJoint(arm.glove,Quaternion.FromToRotation(arm.lowerAxis,axis),w);
        }
        // Let the boots follow the concave floor while sliding around the rim.
        belowStage=LunarAct<0&&tier==0&&lunarPose==41&&u>.18f&&u<.855f;

        PlantFeet();
        suit.SetVector(headId,joints["Head"].position);
        suit.SetMatrix("_HeadFrame",Matrix4x4.Rotate(bind["Head"]*Quaternion.Inverse(joints["Head"].rotation)));
        suit.SetVector(stainId,new Vector4(p.soot+.47f*p.grit,.13f*p.grit,0,.795f*Clamp01(p.soot)));
        void Morph(int k,float value){
            if(morph[k]>=0)skin.SetBlendShapeWeight(morph[k],Lerp(weights[k],100*Clamp01(value),w));
        }
        Morph(0,p.stun);Morph(1,p.stun);Morph(37,p.fear*(1-p.stun));Morph(39,seated+.43f*p.grit);
        Morph(2,Max(Speaking,.56f*p.fear+.17f*seated));Morph(16,p.fear);Morph(28,p.fear);
    }
}
}
