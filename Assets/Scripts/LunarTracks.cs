using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Keep regolith impressions in the ground plane. Depth tests let boots,
    // tyres and displaced parcels pass over existing marks.
    struct Mark {
        public Vector3 point,width,length;
        public float born,force;
        public bool tyre;
    }
    Brush impression;
    readonly Mark[] impressions=new Mark[128];
    readonly Vector3[] lastAxle=new Vector3[3];
    readonly float[] lastTrack={-10,-10,-10};
    readonly float[] anklePeak={.16f,.16f};
    readonly bool[] airborneBoot=new bool[2];
    int markIndex;
    void ClearTracks(){
        System.Array.Clear(impressions,0,impressions.Length);
        System.Array.Clear(airborneBoot,0,airborneBoot.Length);
        System.Array.Clear(traces,0,traces.Length);
        for(int i=0;i<lastTrack.Length;i++)lastTrack[i]=-10;
        if(impression!=null)impression.Flush();
    }
    void MarkGround(Vector3 p,Vector3 side,Vector3 forward,bool tyre,float opacity){
        p.y=.008f;
        impressions[markIndex]=new Mark{point=p,width=side,length=forward,born=time,tyre=tyre,force=opacity};
        markIndex=(markIndex+1)%impressions.Length;
    }
    void TrackVehicle(int k,Transform root,float radius){
        var hub=root.TransformPoint(actionCars[k].wheels[0].localPosition);
        if(hub.y>root.localScale.y*radius+.064f||Abs(hub.x)>2.15f||hub.z>2.82f)return;
        var center=root.TransformPoint(Vector3.Scale(actionCars[k].wheels[0].localPosition,Vector3.right));
        center.y=0;
        if(time-lastTrack[k]>.135f)lastAxle[k]=center;
        lastTrack[k]=time;
        var delta=center-lastAxle[k];
        float distance=delta.magnitude;
        if(distance<.067f)return;
        int count=Min(5,CeilToInt(distance/.081f));
        Vector3 track=delta.normalized;
        Vector3 across=Vector3.Cross(track,Vector3.up);
        float gauge=root.localScale.y*Abs(actionCars[k].wheels[0].localPosition.z);
        if(distance<.46f)for(int j=0;j<count;j++){
            var p=lastAxle[k]+delta*((.5f+j)/count);
            for(int s=-1;s<=1;s+=2)
                MarkGround(p+across*(gauge*s),across*(radius*root.localScale.y*.378f),track*(distance*.46f/count),true,.73f);
        }
        lastAxle[k]=center;
    }
    void PrintFrame(Nicholas actor){
        if(impression==null)impression=new Brush((Texture2D)storm.mainTexture,impressions.Length,"Lunar tracks","MoonTracks");
        for(int k=0;k<2;k++){
            Vector3 boot=k==0?actor.BootL:actor.BootR;
            if(!actor.EVAVisible||boot.z>1.35f||boot.y<.089f){
                airborneBoot[k]=false;anklePeak[k]=.16f;continue;
            }
            if(boot.y>.257f){
                airborneBoot[k]=true;anklePeak[k]=Max(anklePeak[k],boot.y);
            }
            if(airborneBoot[k]&&boot.y<.198f){
                airborneBoot[k]=false;
                float weight=Clamp01((anklePeak[k]-.206f)*1.48f);
                anklePeak[k]=.16f;
                var q=actor.PoseFrame(k==0?"BootL":"BootR");
                var forward=Vector3.ProjectOnPlane(q*Vector3.back,Vector3.up).normalized;
                var side=Vector3.Cross(forward,Vector3.up);
                var center=boot+forward*.081f+side*(k==0?-.042f:.042f);
                if(Vector3.Dot(q*Vector3.up,Vector3.up)>.705f)
                    MarkGround(center,side*.129f,forward*.237f,false,.47f+.38f*weight);
                KickDust(center,.33f+.622f*weight);
            }
        }
        for(int i=0;i<impressions.Length;i++){
            Mark m=impressions[i];float age=time-m.born;
            if(m.force==0||age<0||age>=6.71f)continue;
            float opacity=m.force*(1-StepAt(age,2.44f,6.7f));
            Vector3 a=m.width,b=m.length,c=m.point;
            impression.Add(c-a-b,c+a-b,c+a+b,c-a+b,new Color(m.tyre?1:0,0,0,opacity));
        }
        impression.Flush();
    }
}
}
