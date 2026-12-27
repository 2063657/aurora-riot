namespace Northlight {
// Public commands, prompts, durations and the director all use the same production cue sheet.
// The gaps in the ID space belong to gift animations and the two celebration tiers.
internal sealed class WinterAct {
    public readonly int id;
    public readonly string cn,en,hint,help;
    public readonly float length,span;
    // Each pose, prop and contact cue shares this clock. A fast lead-in and
    // a longer recoil leave time to read the expression without slowing the strike.
    public float Local(float realSeconds) {
        if(realSeconds<=0 || span==length)return realSeconds;
        if(realSeconds>=length)return span+(realSeconds-length);
        float u=realSeconds/length;
        float bias=id==42?.13f:id==8?.44f:id==10?.45f:id==13?.36f:id==7?.27f:id==11?.22f:.08f;
        return span*(u+bias*u*(1-u)*(1.6f-u));
    }
    public float At(float local){
        float a=0,b=length;
        for(int n=0;n<15;n++){
            float mid=(a+b)*.5f;
            if(Local(mid)<local)a=mid;else b=mid;
        }
        return (a+b)*.5f;
    }
    WinterAct(int id,string cn,string en,string hint,string help,float seconds,float runtime=0) {
        this.id=id;this.cn=cn;this.en=en;this.hint=hint;this.help=help;span=seconds;length=runtime>0?runtime:seconds;
    }
    public static readonly WinterAct[] Acts={
        new WinterAct(1,"下雪","SNOW","大雪扑面","for a snow squall",1.48f,2.86f),
        new WinterAct(42,"撞屏","SPLAT","让他一头撞上玻璃","to squish Santa",3.50f,5.82f),
        new WinterAct(0,"爆竹","BANG","炸他一脸灰","to pop a firecracker",1.42f,1.42f),
        new WinterAct(31,"地震","QUAKE","地裂开，他掉进深渊","to split the ground",2.83f,5.05f),
        new WinterAct(2,"跳跃","JUMP","落地震裂广场","to crack the ice",1.33f,3.15f),
        new WinterAct(41,"泡泡糖","BUBBLE","吹破大泡泡","to pop the gum",2.0f,3.34f),
        new WinterAct(30,"冰雹","HAIL","砸得他抱头蹲下","for a hailstorm",3.30f,5.28f),
        new WinterAct(11,"闪电","ZAP","劈出一身黑灰","to zap Santa",1.28f,3.07f),
        new WinterAct(38,"驯鹿冲刺","RUSH","拖着他转三圈再甩开","for a reindeer dash",1.9f,3.52f),
        new WinterAct(34,"爆米花","POPCORN","爆米花从天而降","to bury Santa",1.98f,4.45f),
        new WinterAct(9,"打滑","SLIP","刹不住，仰面摔倒","to skate on ice",2.12f,3.55f),
        new WinterAct(13,"敲钟","BELL","大钟扣住他","to trap Santa",1.85f,3.32f),
        new WinterAct(32,"雪崩","AVALANCHE","让雪浪淹没他","for a snow wave",2.35f,3.82f),
        new WinterAct(12,"狂风","GUST","吹跑圣诞外套","to blow Santa away",2.05f,5.11f),
        new WinterAct(39,"礼物堆","STACK","礼盒压垮他","to pile up gifts",2.25f,3.46f),
        new WinterAct(10,"奶油","PIE","送他一脸奶油","to throw a pie",1.2f,2.95f),
        new WinterAct(36,"磁铁","MAGNET","吸住他的腰带","to yank his belt",2f,3.27f),
        new WinterAct(7,"弹飞","LAUNCH","踩中弹簧飞上天","to launch Santa",1.5f,3.87f),
        new WinterAct(37,"喷嚏","ACHOO","喷嚏吹飞礼盒和小鹿","to make him sneeze",1.9f,3.18f),
        new WinterAct(33,"静电","STATIC","电得胡子炸开","for a fuzzy beard",1.64f,2.95f),
        new WinterAct(40,"糖浆","STICKY","黏住两只靴子","to glue his boots",2.85f,4.63f),
        new WinterAct(8,"砸屏","SMASH","连躲两颗雪球，玻璃接连碎裂","to crack the glass",1.2f,3.05f),
        new WinterAct(35,"大雪球","SNOWBALL","卷着他打滚","to roll Santa up",2.15f,3.68f)
    };
    static readonly WinterAct rescue=new WinterAct(3,"救援","SAVE","恢复正常","to rescue Santa",1.25f);
    public static WinterAct Get(int id){
        foreach(var act in Acts)if(act.id==id)return act;
        return rescue;
    }
    public static int Map(string text){
        foreach(var act in Acts)if(act.cn==text||string.Equals(act.en,text,System.StringComparison.OrdinalIgnoreCase))return act.id;
        switch(text.ToLowerInvariant()){
            case "救":case "救援":case "拯救":case "save":case "rescue":return 3;
            case "风":case "龙卷":case "storm":return 1;
            case "弹":case "弹跳":return 2;
            case "炸弹":case "firecracker":case "星星":case "飞":case "失重":case "fly":return 0;
            case "碎屏":return 8;
            case "冰面":case "冰面打滑":case "滑倒":case "香蕉":return 9;
            case "派":return 10;
            case "打雷":case "lightning":return 11;
            case "earthquake":return 31;
            case "雪球":case "巨雪球":case "巨型雪球":return 35;
            case "驯鹿":case "reindeer":return 38;
            case "糖浆黏住":case "糖浆粘住":case "syrup":return 40;
            case "泡泡":case "gum":return 41;
            case "乱窜撞屏":case "贴脸":return 42;
            default:return -1;
        }
    }
}
}
