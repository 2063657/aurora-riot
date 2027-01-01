using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    // A separate contact patch under each outsole keeps a grounded foot readable
    // even in the original square, where the planar sun shadow is not drawn.
    readonly Transform[] bootContacts=new Transform[2];
    MoonKit suits;
    void MoonGearFrame(float t,Nicholas actor){
        if(!bootContacts[0]){
            var mat=Mat("Shade",new Color(.008f,.009f,.022f,.86f));
            mat.mainTexture=Glow(14);
            for(int i=0;i<2;i++){
                bootContacts[i]=Quad("Heel and toe shadow",mat);
                bootContacts[i].localScale=new Vector3(.53f,.82f,1);
            }
        }
        for(int i=0;i<2;i++){
            var patch=bootContacts[i];
            bool left=i==0;
            var foot=left?actor.BootL:actor.BootR;
            var q=actor.PoseFrame(left?"BootL":"BootR");
            float alpha=1-SmoothStep(0,1,InverseLerp(.17f,.39f,foot.y));
            bool show=alpha>0&&foot.y>.10f&&actor.EVAVisible&&cam.fieldOfView>32&&(cam.cullingMask&1)!=0;
            if(patch.gameObject.activeSelf!=show)patch.gameObject.SetActive(show);
            if(!show)continue;
            var p=foot+q*new Vector3(left?-.051f:.051f,-.159f,-.076f);
            patch.SetPositionAndRotation(new Vector3(p.x,.002f,p.z),Quaternion.Euler(90,q.eulerAngles.y+(left?16:-16),0));
            patch.localScale=new Vector3(.53f,.82f,1)*(alpha*actor.StageSize);
        }
        bool active=Theme=="moon"&&!actor.AtGlass&&cam.fieldOfView>32;
        if(active&&suits==null)suits=new MoonKit(this);
        suits?.Move(t,actor,active);
    }

    // All hard parts are rigid local meshes. Each attachment follows a calibrated
    // bone frame so a deliberate twist of a foot or head moves the hardware too.
    sealed class MoonKit {
        static readonly Color white=new Color(.884f,.9f,.92f,.29f);
        static readonly Color steel=new Color(.41f,.49f,.58f,.64f);
        static readonly Color gasket=new Color(.037f,.053f,.081f,.27f);
        static readonly Color gold=new Color(.969f,.59f,.139f,.68f);
        static readonly Color lamp=new Color(.19f,.91f,1,.25f);
        static readonly Color red=new Color(.82f,.058f,.026f,.35f);
        readonly Material paint=Mat("NoelFoil",Color.white);
        readonly Transform kit=new GameObject("Lunar expedition").transform;
        readonly Transform beacon,saddle,reindeer;
        public MoonKit(Plaza plaza){
            reindeer=plaza.deer;
            saddle=Relay(out beacon);
        }
        Transform Relay(out Transform light){
            var m=new Mould();
            m.Block(steel,0,.482f,-.073f,.237f,.088f,.251f);
            for(int s=-1;s<=1;s+=2){
                m.Block(white,s*.128f,.392f,-.089f,.094f,.151f,.194f);
                m.Block(gold,s*.181f,.409f,-.089f,.018f,.049f,.167f);
                m.Block(gasket,s*.181f,.359f,-.089f,.018f,.028f,.163f);
            }
            m.Disk(white,0,.554f,-.092f,.078f,.083f);
            m.Disk(steel,0,.667f,-.092f,.011f,.182f);
            var radio=m.Attach(kit,paint,"Tracking relay");
            m=new Mould();m.Bead(lamp,0,0,0,.025f);
            light=m.Attach(radio,paint,"Transponder",0,.758f,-.092f);
            return radio;
        }

        public void Move(float t,Nicholas actor,bool active){
            if(kit.gameObject.activeSelf!=active)kit.gameObject.SetActive(active);
            if(!active)return;
            if(saddle.gameObject.activeSelf!=reindeer.gameObject.activeInHierarchy)
                saddle.gameObject.SetActive(reindeer.gameObject.activeInHierarchy);
            saddle.SetPositionAndRotation(reindeer.position,reindeer.rotation);
            beacon.localScale=Vector3.one*(1+.42f*Pow(Max(0,Cos(5*t)),8));
        }
    }
}
}
