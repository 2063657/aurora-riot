using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Keep the same physics body while it is out of play. The replacement
    // inherits the collision radius but gets a new wrapper and drop position.
    public bool ReplacementIdle;
    float idleDelivery;
    int nextDelivery;
    void MoveFromWell(FloorItem item,Vector3 target){
        if(item.missing||item.falling)return;
        target.z=Clamp(target.z,-.74f,cam.aspect>1?2.18f:3.09f);
        float limit=.238f*(6+target.z)-item.radius;
        target.x=Clamp(target.x,-limit,limit);
        target.y=0;
        item.offset=target;
        item.aloft=false;
        item.airPosition=item.Position;
        var roll=target.normalized*(.46f+.53f*item.mobility);
        item.velocity=roll+Vector3.up*(1.43f+.94f*item.mobility);
        item.model.SetPositionAndRotation(item.Position,item.rotation);
        item.Contact(item.Position,0);
    }
    void QueueParcel(FloorItem item){
        item.missing=true;
        item.model.gameObject.SetActive(false);
        item.contact.gameObject.SetActive(false);
        item.velocity=Vector3.zero;
        item.burnAt=-100;
        idleDelivery=0;
    }
    void RefillFloor(float dt){
        bool away=Theme!="plaza";
        if(away&&paperFlakes!=null){
            if(paperFlakes.root.gameObject.activeSelf)paperFlakes.root.gameObject.SetActive(false);
            if(glitteringIce.root.gameObject.activeSelf)glitteringIce.root.gameObject.SetActive(false);
        }
        if(!away&&(!ReplacementIdle||faultLive||spectacle!=0)){
            idleDelivery=0;
            return;
        }
        idleDelivery=Min(3,idleDelivery+dt);
        if(!away&&idleDelivery<2.64f)return;
        int left=2;
        for(int n=0;n<stock.Length;n++){
            int index=(n+nextDelivery)%stock.Length;
            var item=stock[index];
            if(away)item.burnAt=item.snappedAt=-100;
            if(!item.missing)continue;
            item.missing=false;
            if(!away){
                Restock(item);
                ScatterDelivery(item);
                item.offset.y=5.46f+.83f*left;
                item.velocity.y=-2.55f;
            }else item.offset.y=0;
            item.airPosition=item.Position;
            item.model.SetPositionAndRotation(item.Position,item.rotation);
            item.model.gameObject.SetActive(true);
            item.Contact(item.Position,item.offset.y);
            if(!away&&--left==0){
                nextDelivery=(index+1)%stock.Length;
                idleDelivery=1.69f;
                break;
            }
        }
    }
    void BreakParcel(FloorItem item,bool burnt){
        item.snappedAt=time;
        item.scorched=burnt;
        item.breakPoint=item.Position+Vector3.up*item.pivot;
        QueueParcel(item);
        Burst(item.breakPoint,burnt?Amber:item.dye>=0?parcelDyes[item.dye]:Ice,16,burnt?1.24f:2.16f);
    }
    void StrikeParcels(Vector3 at,float power){
        // Use the same radius as BrokenPavement's inner bed. The pressure
        // front is local, and a gift already high above a strike clears it.
        float rim=.56f*(.16f+.77f*power);
        fright=Max(fright,Min(1,power));
        foreach(var item in stock){
            if(item.missing||item.falling||item.aloft)continue;
            var d=item.offset-at;
            d.y=item.offset.y;
            float gap=d.magnitude-item.radius;
            if(gap<=rim){
                BreakParcel(item,false);
                continue;
            }
            float flow=1-InverseLerp(rim,2.1f*rim+.13f,gap);
            if(flow<=0)continue;
            d.y=0;
            item.velocity+=item.mobility*flow*(d.normalized*2.87f+Vector3.up*(2.8f+1.77f*power));
        }
    }
    void IgniteParcels(Vector3 point,float radius){
        // A flame cannot ignite a distant parcel or one behind the boot.
        foreach(var item in stock){
            if(item.missing||item.falling||item.aloft||item.burnAt>=0)continue;
            var d=item.offset-point;
            d.y=Clamp(point.y,item.offset.y,item.offset.y+item.size)-point.y;
            float reach=radius+.86f*item.radius;
            if(d.sqrMagnitude<=reach*reach)item.burnAt=time;
        }
    }
    Scatter paperFlakes,glitteringIce;
    void MakeShards(){
        // Little bent, torn squares of wrapping paper. Two-sided material
        // keeps the metallic underside visible as each fragment spins.
        var craft=new NoelCraft();
        craft.Patch(3,2,NoelCraft.gold,(u,v)=>P(2*u-1,(v-.5f)*1.42f+.15f*Sin(14*u+v),.38f*Sin(4*u+v)));
        paperFlakes=new Scatter("Torn wrapping",null,craft.Finish("Folded foil"),brassPaint,scatterShade,152);
        glitteringIce=new Scatter("Ice chips",null,Nugget(4,5),iceStone,scatterShade,64);
        paperFlakes.root.gameObject.SetActive(false);
        glitteringIce.root.gameObject.SetActive(false);
    }
    void ParcelDebris(float t){
        if(paperFlakes==null)MakeShards();
        bool paper=false;
        for(int k=0;k<stock.Length;k++){
            var item=stock[k];
            if(item.burnAt>=0){
                float burn=t-item.burnAt;
                if(burn>=.47f)BreakParcel(item,true);
                else{
                    float light=.29f+.71f*StepAt(burn,0,.26f);
                    var origin=item.Position+P(0,item.pivot,-item.radius*.62f);
                    for(int j=-1;j<=1;j++){
                        var p=origin+P(j*.5f*item.radius,0,0);
                        Flame(p,P(.057f*Sin(19*t+j),light*(.47f-.13f*Abs(j)),0),.23f,light,19+k+j);
                        Puff(p+P(0,.29f+burn,-.04f),.54f,light*.62f,k+j,.56f-light*.54f);
                    }
                }
            }
            float age=t-item.snappedAt;
            if(age<0||age>1.14f)continue;
            paper=true;
            var at=item.breakPoint;
            for(int j=0;j<14;j++){
                int n=k*19+j;
                float q=SeedFx(n+9),speed=(item.scorched?.56f:1.34f)*(.51f+q);
                var p=at+RadFx(2.4f*j+k)*(speed*(1-Exp(-2.88f*age)));
                float r=(.025f+.052f*q)*EaseFx(1.14f,.62f,age);
                p.y=at.y*EaseFx(.39f,0,age)+r+Bounce(age,1.39f+3.46f*SeedFx(n+78),14);
                paperFlakes.Add(p,r,Min(age,.91f)*(471+541*q),n);
                if(item.scorched&&j<4)Puff(p+Vector3.up*.12f,.23f+.53f*age,
                    .67f*EaseFx(.93f,.23f,age),n,Exp(-6*age));
            }
        }
        if(paper)paperFlakes.Submit();
        if(paperFlakes.root.gameObject.activeSelf!=paper)paperFlakes.root.gameObject.SetActive(paper);
        float since=t-landingAt;
        bool chips=since>=0&&since<.97f;
        if(chips){
            for(int i=0;i<52;i++){
                float q=SeedFx(175+i),u=since;
                var p=landingSite+RadFx(2.4f*i)*(.32f+(.52f+q*1.23f)*(1-Exp(-4*u)));
                float r=(.019f+.067f*q)*EaseFx(.97f,.53f,u);
                p.y+=r*.61f+Bounce(u,2.3f+2.9f*SeedFx(i+97),15);
                glitteringIce.Add(p,r,Min(u,.73f)*(269+891*q),i);
            }
            glitteringIce.Submit();
        }
        if(glitteringIce.root.gameObject.activeSelf!=chips)glitteringIce.root.gameObject.SetActive(chips);
    }
}
}
