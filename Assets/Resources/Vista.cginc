// The real-time pass adds local illumination. The underlying landmarks stay registered
// to the plate during camera shake, and never stretch with the window.
float3 scenery(float2 p,float3 col,float t){
    float wide=step(_MainTex_TexelSize.w,_MainTex_TexelSize.z);
    if(_Away<2.5){
        float shaft=p.x+.22*(1.-p.y)+.013*sin(4.*p.y+t*.61);
        float shafts=sin(33.*shaft+.62*t)+.56*sin(72.*shaft-1.08*t);
        float2 q=float2((p.x-.5)*1.8,p.y*3.4);
        float ripple=sin(q.x*16.+t*1.1+sin(q.y*12.))+cos(q.y*25.-t*1.9+cos(q.x*12.));
        float flash=pow(saturate(1.-abs(ripple)),5.)*(1.-smoothstep(.27,.445,p.y));
        col=col*(.914+.046*shafts)+float3(.35,.92,1.)*(.136*flash+.053*max(0.,shafts)*p.y);
    }else if(_Away<3.5){
        float dust=(.59+.25*sin(p.x*17.-t*.45+sin(p.y*16.+t*.88))+.16*sin(t+p.x*34.-p.y*48.));
        float band=exp2(-pow(abs(p.y-.512)*12.,2.));
        col=lerp(col,float3(.96,.577,.294),.19*band*dust);
        col+=float3(.1,.75,1.)*smoothstep(.05,.38,col.b-col.r)*(.26+.18*sin(2.*t));
    }else if(_Away<4.5){
        float m=p.x*33.+p.y*11.;
        float pools=sin(m+sin(p.y*8.+t*.37))+sin(1.77*m+.49*t+1.6*sin(p.y*32.));
        col+=float3(1.,.87,.57)*.078*saturate(pools)*smoothstep(.52,.1,p.y);
        float falls=smoothstep(.55,.66,p.y)*(1.-smoothstep(.75,.82,p.y))*smoothstep(.43,.64,col.b);
        falls*=smoothstep(.49,.67,p.x)*(1.-smoothstep(.89,.99,p.x));
        float streak=sin(517.*p.x+9.*sin(301.*p.x));
        float spray=sin(169.*p.y+6.4*t+5.*streak)*cos(79.*p.y+2.5*t+streak);
        col+=falls*float3(.044,.052,.059)*spray;
    }else if(_Away<5.5){
        float lava=smoothstep(.23,.59,col.r-col.b);
        float flow=sin(109.*p.y+4.2*t+3.*sin(16.*p.x+2.3*t))+sin(24.*(p.x+p.y)+2.1*t);
        col+=float3(1.,.47,.034)*lava*(.059+.099*flow);
        float sea=smoothstep(.39,.45,p.y)*(1.-smoothstep(.6,.65,p.y))*smoothstep(.035,.23,col.b-col.r);
        float wave=sin(155.*p.y+12.*p.x-4.*t+sin(37.*p.x+2.*t))+sin(313.*p.y-2.3*t);
        col+=float3(.46,.76,.96)*sea*pow(saturate(.52*wave),3.)*.39;
        float2 summit=lerp(float2(.176,.797),float2(.203,.791),wide);
        col+=float3(.98,.34,.03)*beacon(p,summit,.077)*(.16+.13*sin(t*6.15));
    }else{
        float lamps=smoothstep(.4,.8,col.r)*smoothstep(.17,.4,col.r-col.b);
        float wave=.5+.5*cos(24.*p.x-2.9*t);
        col+=float3(.96,.65,.25)*lamps*.27*wave;
        col+=float3(.09,.132,.18)*smoothstep(.54,.88,col.b)*sin(p.x*130.+t*1.45)*smoothstep(.66,.82,p.y);
    }
    return col;
}
