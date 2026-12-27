"""Filter unit arm directions only. No image or per-frame history is saved."""
from math import sqrt, exp, pi
from time import monotonic

def distance(a,b):
    return sqrt(sum((x-y)**2 for x,y in zip(a,b)))

class ArmFilter:
    def __init__(self):
        self.last={}
        self.pending={}
        self.quiet=[0.,0.,0]

    def sample(self,key,vector,now):
        prev=self.last.get(key)
        if prev is None or now-prev[0]>.30:
            self.pending.pop(key,None)
            self.last[key]=(now,vector,vector)
            return vector
        last,old,raw=prev
        dt=max(.008,min(.10,now-last))
        delta=distance(old,vector)
        # A very large single-frame jump in depth must persist for two samples.
        if delta>1.02 and dt<.09 and key not in self.pending:
            self.pending[key]=now
            return old
        self.pending.pop(key,None)
        # Use chord length: ~1.6 degree dead zone, full response by 18 degrees.
        motion=max(0.,min(1.,(delta-.028)/.28))
        cutoff=.85+9.5*motion*motion
        gain=(1-exp(-2*pi*cutoff*dt))*min(1.,max(0.,(delta-.028)/.05))
        out=tuple(x+gain*(y-x) for x,y in zip(old,vector))
        length=sqrt(sum(x*x for x in out))
        out=tuple(x/length for x in out) if length>.001 else vector
        step=distance(raw,vector)
        if delta<.12 and step<.12:
            self.quiet[0]+=step
            self.quiet[1]+=distance(old,out)
            self.quiet[2]+=1
        self.last[key]=(now,out,vector)
        return out

    def apply(self,packet,now=None):
        now=monotonic() if now is None else now
        for side in ('l','r'):
            arm=packet.get(side)
            if not arm or not arm.get('visible'): continue
            for segment in ('a','b'):
                if segment=='b' and not arm.get('hand'): continue
                keys=[segment+i for i in 'xyz']
                values=tuple(float(arm[k]) for k in keys)
                for k,v in zip(keys,self.sample(side+segment,values,now)):
                    arm[k]=round(v,5)
        return packet
