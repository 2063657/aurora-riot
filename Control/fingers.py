"""Per-joint hand signals. Coordinates are mirrored before inference."""
import math
import numpy as np
from itertools import permutations
def unit(x):
    return x/max(1.e-7,np.linalg.norm(x))
def degrees(x,y):
    return math.degrees(math.acos(float(np.clip(unit(x)@unit(y),-1,1))))
def saturate(x):
    return min(1.,max(0.,float(x)))
def hand_frame(points,uv):
    p=np.array([[q.x,-q.y,q.z] for q in points],dtype=float)
    if p.shape!=(21,3) or not np.isfinite(p).all():return None
    d=unit(p[9]-p[0]);a=unit(p[5]-p[17]);w=np.linalg.norm(p[5]-p[17])
    if w<.012 or abs(a@d)>.94:return None
    a=unit(a-(a@d)*d)
    bend=[];closed=[]
    for i in [1,5,9,13,17]:
        x,y,z=p[i+1]-p[i],p[i+2]-p[i+1],p[i+3]-p[i+2]
        if i==1:
            reach=np.linalg.norm(p[4]-p[5])/w
            thumb=saturate((1.04-reach)/.56)
            bend += [thumb,saturate((degrees(x,y)-10)/45),saturate((degrees(y,z)-8)/48)]
        else:
            joints=[saturate((degrees(p[i]-p[0],x)-15)/62),
                    saturate((degrees(x,y)-10)/77),saturate((degrees(y,z)-8)/54)]
            ratio=np.linalg.norm(p[i+3]-p[0])/max(.001,np.linalg.norm(p[i]-p[0]))
            score=max(.45*joints[0]+.55*joints[1],saturate((1.65-ratio)/.63))
            closed.append(score)
            bend.extend(joints)
    gap=np.linalg.norm(p[8]-p[20])/w
    spread=saturate((gap-1.)/.85)
    curl=sum(closed)/4
    tip=uv[4];base=uv[2]
    upward=base.y-tip.y>.46*max(abs(base.x-tip.x),.008)
    if min(closed)>.53 and curl>.70:
        thumbs=upward and reach>.63 and degrees(p[3]-p[2],p[4]-p[3])<38 and tip.y<min(uv[i].y for i in [5,9,13,17])
        pose=3 if thumbs else 2
        bend=([0.]*3 if thumbs else [1.]*3)+[1.]*12
        spread=0
    elif max(closed)<.37 and curl<.23:
        pose=1
        bend[3:]=[v*.38 for v in bend[3:]]
    elif closed[0]<.28 and min(closed[1:])>.66:
        pose=5
        bend[3:]=[0.]*3+[1.]*9
    else:pose=4
    return dict(pose=pose,curl=[round(v,3) for v in bend],spread=round(spread,3),
                **dict(zip(('dx','dy','dz','tx','ty','tz'),np.round(np.r_[d,a],4).tolist())))

def attach(packet,results,body,side,ratio):
    valid=[]
    for i,uv in enumerate(results.hand_landmarks):
        value=hand_frame(results.hand_world_landmarks[i],uv)
        if value is not None:valid.append((uv[0],value,results.handedness[i][0].category_name))
    if not valid:return
    pose=body.pose_landmarks[0] if body.pose_landmarks else None
    def cost(item,index):
        wrist,_,label=item
        if pose is not None:
            target=pose[side[index]+4]
            if target.visibility>.43 and target.presence>.45 and 0<target.x<1 and 0<target.y<1:
                return math.hypot(wrist.x-target.x,ratio*(wrist.y-target.y))
        fallback=.18 if label!=('Left','Right')[index] else 0.
        return .10+abs(wrist.x-(.24,.76)[index])*.45+fallback
    slots=min(permutations((0,1),len(valid)),key=lambda t:sum(cost(h,j) for h,j in zip(valid,t)))
    for hand,j in zip(valid,slots):
        packet[('fingersL','fingersR')[j]]=hand[1]
