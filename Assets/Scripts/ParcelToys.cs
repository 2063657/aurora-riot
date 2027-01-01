using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    static readonly Color[] wrapPalette={
        new Color(.21f,.74f,1),new Color(1,.82f,.59f),new Color(.72f,.47f,1),
        new Color(1,.34f,.54f),new Color(.21f,.9f,.73f),new Color(1,.55f,.39f),
        new Color(.095f,.43f,.52f),new Color(.48f,.53f,1),new Color(.8f,.225f,.395f),
        new Color(.86f,.97f,1),new Color(.47f,.87f,.235f)
    };

    static Transform PlushRabbit(Material finish){
        var m=new Mould();
        var white=Mould.ivory;
        var blush=new Color(1,.45f,.58f,.26f);
        var velvet=new Color(.48f,.25f,.81f,.25f);
        m.Oval(white,0,.35f,0,.282f,.32f,.25f);
        m.Oval(white,0,.694f,-.035f,.383f,.332f,.316f);
        m.Bead(white,0,.25f,.29f,.122f);
        for(int s=-1;s<=1;s+=2){
            m.Oval(white,s*.201f,1.122f,0,.116f,.335f,.099f,-s*13);
            m.Oval(blush,s*.201f,1.128f,-.068f,.068f,.257f,.04f,-s*13);
            m.Bead(Mould.black,s*.153f,.706f,-.32f,.048f);
            m.Bead(white,s*.153f-.014f,.722f,-.36f,.014f);
            m.Oval(blush,s*.232f,.628f,-.278f,.064f,.029f,.018f);
            m.Oval(white,s*.177f,.107f,-.135f,.145f,.107f,.195f,-s*15);
            m.Oval(white,s*.274f,.328f,-.104f,.084f,.169f,.106f,s*21);
            m.Oval(velvet,s*.11f,.409f,-.254f,.116f,.073f,.081f,s*12);
        }
        m.Bead(Mould.gold,0,.41f,-.315f,.058f);
        m.Oval(blush,0,.637f,-.358f,.049f,.035f,.026f);
        m.work.Pipe(10,.012f,Mould.cake,u=>new Vector3(.137f*(u-.5f),.574f-.019f*Sin(u*PI),-.335f));
        return m.Attach(null,finish,"Lavender bow bunny");
    }

    static Transform ClockworkBot(Material finish,bool rose=false){
        var m=new Mould();
        var enamel=rose?new Color(1,.21f,.36f,.42f):new Color(.079f,.63f,.94f,.46f);
        var steel=new Color(.21f,.279f,.405f,.82f);
        m.Block(enamel,0,.486f,0,.496f,.419f,.336f);
        m.Block(Mould.ivory,0,.49f,-.18f,.356f,.281f,.034f);
        for(int j=0;j<3;j++)m.Block(steel,0,.435f+.056f*j,-.2f,.233f,.022f,.015f);
        m.Disk(Mould.gold,0,.725f,0,.143f,.077f);
        m.Block(enamel,0,.96f,0,.733f,.436f,.415f);
        m.Block(Mould.black,0,.978f,-.212f,.633f,.301f,.048f);
        m.Disk(Mould.gold,0,1.248f,0,.028f,.168f);
        m.Bead(Mould.red,0,1.355f,0,.079f);
        for(int s=-1;s<=1;s+=2){
            m.Disk(Mould.trim,s*.146f,.996f,-.257f,.093f,.053f,2);
            m.Bead(Mould.ivory,s*.146f,.996f,-.278f,.062f);
            m.Disk(Mould.gold,s*.38f,.95f,0,.135f,.086f,0);
            m.Disk(steel,s*.15f,.221f,0,.086f,.25f);
            m.Block(enamel,s*.15f,.087f,-.043f,.254f,.174f,.402f);
            m.Bead(steel,s*.297f,.612f,0,.103f);
            m.Block(Mould.gold,s*.343f,.494f,0,.12f,.265f,.137f,17*s);
            m.Bead(steel,s*.394f,.349f,0,.104f);
        }
        return m.Attach(null,finish,"Tin space explorer");
    }

    static Transform RocketToy(Material finish){
        var m=new Mould();
        var blue=new Color(.105f,.46f,.89f,.43f);
        m.Lathe(Mould.black,0,.16f,0,.184f,.12f,.179f);
        m.Lathe(blue,0,.324f,0,.156f,.276f,.248f);
        m.Disk(Mould.ivory,0,.651f,0,.275f,.43f);
        m.Disk(Mould.gold,0,.853f,0,.28f,.056f);
        m.Lathe(Mould.red,0,1.067f,0,.271f,.03f,.383f);
        m.Bead(Mould.gold,0,1.255f,0,.034f);
        for(int s=-1;s<=1;s+=2){
            m.Disk(Mould.gold,0,.662f,s*.263f,.157f,.064f,2);
            m.Disk(Mould.blue,0,.662f,s*.297f,.119f,.014f,2);
            m.Bead(Mould.sky,-.033f,.703f,s*.304f,.036f);
            m.Oval(blue,s*.296f,.245f,0,.094f,.274f,.095f,-s*27);
            m.Disk(Mould.red,s*.399f,.051f,0,.075f,.102f);
        }
        return m.Attach(null,finish,"Moon rocket");
    }
}
}
