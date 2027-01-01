using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Seats are in the mounting frames, independent of the imported FBX axes.
    static readonly Vector3 CoreSeat=new Vector3(0,.198f,-.498f);
    static readonly Vector3 EmitterSeat=new Vector3(0,.141f,-.091f);
    readonly Material[] plated=new Material[4];
    Renderer faceVisor;
    readonly ServoHand[] servo=new ServoHand[2];

    sealed class ServoHand {
        readonly Transform[] segments=new Transform[15];
        readonly Quaternion[] rest=new Quaternion[15];
        readonly Vector3[] hinge=new Vector3[15];

        public ServoHand(Transform hand){
            // Resolve the flex axes before mirroring the other hand. Each hinge
            // is relative to its parent's bind frame, never to the previous pose.
            foreach(Transform part in hand.GetComponentsInChildren<Transform>(true)){
                string name=part.name;
                if(name.Length!=8||!name.StartsWith("Digit"))continue;
                int finger=name[5]-'0',joint=name[7]-'0';
                int k=3*finger+joint;
                segments[k]=part;
                rest[k]=part.localRotation;
                Vector3 axis=finger==4?P(-.38f,-.80f,.17f).normalized:Vector3.left;
                hinge[k]=part.parent.InverseTransformDirection(hand.TransformDirection(axis));
            }
        }
        public void Pose(float t,bool firingHand){
            float u=t-(firingHand?0:.071f);
            float test=GateAt(u,2.56f,2.80f,2.96f,3.16f);
            // After testing both fists, show the palms. Only the brace hand
            // closes again; keep the emitting palm clear through the shot.
            float cock=firingHand?0:GateAt(u,3.51f,3.72f,4.11f,4.27f);
            float fist=GateAt(t,4.38f,4.56f,4.63f,4.86f);
            float scramble=GateAt(t,5.27f,5.53f,5.86f,6.15f);
            for(int f=0;f<5;f++){
                float close=Clamp01(.37f*(1-StepAt(u,2.28f,2.56f))+test+.96f*cock+fist+
                    scramble*(.51f+.49f*Sin(23*u+.53f*f)));
                for(int j=0;j<3;j++){
                    int k=f*3+j;
                    float hingeAngle=f==4?(j==0?31:24):j==0?53:j==1?68:36;
                    segments[k].localRotation=Quaternion.AngleAxis(hingeAngle*close,hinge[k])*rest[k];
                }
            }
        }
    }

    void ImportArmor(Transform parent){
        // Left / right share the same mesh and maps. Keep a separate skeleton
        // per hand so one gauntlet can fire while the other catches the wearer.
        void Mount(int index,int material,string resource,string socket,float at,int side,Vector3 offset,Vector3 size){
            var node=Sprig(resource+" lock",parent);
            outerSuit[index]=new Plate{model=node,socket=socket,at=at,side=side,offset=offset};
            var pivot=Sprig("Fitting",node);
            var frame=Sprig(resource,pivot);
            frame.localRotation=Quaternion.Euler(0,180,0);
            var path="Solstice/"+resource;
            var mesh=Object.Instantiate(Resources.Load<GameObject>(path),frame.transform,false);
            if(!plated[material]){
                var coating=plated[material]=new Material(shellFinish);
                coating.EnableKeyword("PLATED");
                coating.SetTexture("_Enamel",Resources.Load<Texture2D>(path+"_albedo"));
                coating.SetTexture("_Surface",Resources.Load<Texture2D>(path+"_surface"));
            }
            var renderer=mesh.GetComponentInChildren<Renderer>();
            renderer.sharedMaterial=plated[material];
            if(renderer is SkinnedMeshRenderer skin){
                skin.updateWhenOffscreen=true;
                servo[index-10]=new ServoHand(pivot);
            }
            pivot.localScale=size;
        }
        Mount(2,0,"Heart","Chest",1.18f,-1,P(0,-.138f,-.036f),P(1.52f,1.065f,1.55f));
        Mount(9,1,"Helm","Head",2.99f,1,P(0,.18f,-.055f),P(.84f,.80f,.88f));
        // Close the opening in the imported mask. Keep the filter, inset
        // slats and optics parented to the helmet even when it flies free.
        var mask=new Mould();
        mask.Oval(mechCoal,0,-.15f,-.218f,.226f,.19f,.15f);
        mask.Block(mechSteel,0,-.174f,-.348f,.256f,.121f,.038f);
        mask.Block(mechCoal,0,-.174f,-.362f,.211f,.104f,.026f);
        for(int i=-1;i<=1;i++)
            mask.Block(mechSteel,0,-.174f+.029f*i,-.375f,.175f-.041f*Abs(i),.009f,.011f);
        for(int side=-1;side<=1;side+=2){
            Lamina(mask,mechCoal,side,.289f,.399f,3,39,.008f,.035f,.057f);
            Lamina(mask,mechCell,side,.3f,.412f,6,32,.01f,.029f,.021f);
            mask.Disk(mechBrass,.116f*side,-.188f,-.362f,.009f,.018f,2);
        }
        faceVisor=mask.Attach(outerSuit[9].model,shellFinish,"Optics and vent").GetComponent<Renderer>();
        for(int j=0;j<2;j++){
            int side=j==0?-1:1;
            string joint=j==0?"GloveL":"GloveR";
            Mount(5+j,2,"Bracer",joint,1.96f+.19f*j,side,Vector3.zero,P(-side*.70f,.69f,.42f));
            Mount(10+j,3,"Hand",joint,2.31f+.14f*j,side,Vector3.zero,P(-side*.527f,.527f,.527f));
        }
    }

    static void DockArm(Plate plate,Nicholas santa,int index,float t){
        int s=plate.side;
        santa.SocketFrame(s<0?"ForeL":"ForeR",out var elbow,out _);
        santa.SocketFrame("Chest",out _,out var body);
        Vector3 aim=(plate.fixedPos-elbow).normalized;
        // Aim the sleeve from elbow to wrist. Use a separate wrist joint
        // so the palm can turn toward the lens and then hinge skyward.
        var axis=plate.fixedRot*Vector3.up;
        if(index<10){
            plate.fixedPos-=aim*.102f;
            plate.fixedRot=Quaternion.LookRotation(-aim,axis);
            return;
        }
        plate.fixedPos+=aim*.071f;
        var neutral=plate.fixedRot*Quaternion.Euler(0,0,-s*90);
        float open=GateAt(t,2.69f,3.12f,3.62f,3.90f);
        float fire=s<0?GateAt(t,3.47f,3.82f,4.31f,4.59f):0;
        var display=body*Quaternion.Euler(-8,-s*15,-s*17);
        var raised=Quaternion.LookRotation(P(.11f,-1,.29f),Vector3.back);
        plate.fixedRot=Quaternion.Slerp(Quaternion.Slerp(neutral,display,open),raised,fire);
    }

    void Energize(float t,float charge,float fault,Vector3 core){
        foreach(Material finish in plated){
            finish.SetTexture("_Square",backdrop.mainTexture);
            finish.SetFloat("_Charge",charge);
        }
        // After the visor loses power its emergency cells blink twice,
        // once when the helmet rebounds and again as it is thrown away.
        float blinkBack=GateAt(t,7.99f,8.02f,8.08f,8.13f)+GateAt(t,8.76f,8.86f,8.89f,8.96f);
        podState.SetFloat("_Engine",-Max(fault,blinkBack));
        podState.SetFloat("_Charge",Max(charge,blinkBack));
        faceVisor.SetPropertyBlock(podState);
        podState.Clear();
        if(t<2.29f||t>5.66f)return;
        float prime=GateAt(t,2.93f,3.32f,3.6f,3.83f);
        float focus=GateAt(t,3.39f,3.76f,3.84f,4.14f);
        for(int j=0;j<2;j++){
            Transform hand=outerSuit[10+j].model;
            Vector3 palm=hand.TransformPoint(EmitterSeat);
            float boot=GateAt(t,2.31f+.14f*j,2.51f+.14f*j,2.62f+.14f*j,2.78f+.14f*j);
            float pulse=Max(boot,charge*(.48f+.31f*Sin(20*t+j)))+(j==0?focus:0);
            var tone=Color.Lerp(Ice,Amber,fault);
            haze.Dot(palm,.75f+.51f*pulse,Tint(tone,.39f*pulse));
            stars.Dot(palm,.22f+.32f*pulse,Tint(Color.white,Min(1,pulse)),t);
            if(prime>0||(focus>0&&j==0)){
                // Two paths prime the breastplate, which returns the charge to the raised palm.
                bool outbound=t>3.56f;
                if(outbound&&j!=0)continue;
                var elbow=outerSuit[5+j].model.position+Vector3.back*.23f;
                var joint=outerSuit[3+j].model.position+Vector3.back*.334f;
                for(int k=0;k<20;k++){
                    float q=Repeat((t-(outbound?3.56f:2.93f))*2.65f-.011f*k,1);
                    float u=outbound?1-q:q;
                    var x=Vector3.Lerp(palm,elbow,u);
                    var y=Vector3.Lerp(elbow,joint,u);
                    var z=Vector3.Lerp(joint,core,u);
                    var arc=Vector3.Lerp(Vector3.Lerp(x,y,u),Vector3.Lerp(y,z,u),u);
                    sparks.Dot(arc,.101f-.003f*k,Tint(k<4?Color.white:Ice,(1-k*.049f)*(outbound?focus:prime)));
                }
            }
        }
        if(fault>.01f){
            float blink=fault*(.62f+.38f*Cos(34*t));
            haze.Dot(core,.86f,Tint(Rose,.47f*blink));
            stars.Dot(core,.41f,Tint(Amber,blink),t);
        }
    }
}
}
