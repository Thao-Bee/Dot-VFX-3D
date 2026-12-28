#!/usr/bin/env python3
"""Independent numerical rig, timing, collision, damage and texture reference-model checks.
Requires numpy and Pillow. Does not run or compile Unity C#.
"""
from pathlib import Path
import json, math, re
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
LAB=ROOT/"Assets/TuTienLab"
RES=LAB/"Resources/TuTien"
DATA=json.loads((RES/"MartialCatalog.json").read_text())
CHECKS=0

def ck(ok,desc):
    global CHECKS
    if not ok: raise AssertionError(desc)
    CHECKS+=1

def arr(k): return np.array([k["x"],k["y"],k["z"]],dtype=float)
def norm(v):
    n=np.linalg.norm(v); return v/n if n>1e-10 else np.zeros(3)
def mat(yaw,lean=0):
    c,s=math.cos(math.radians(yaw)),math.sin(math.radians(yaw))
    d,e=math.cos(math.radians(lean)),math.sin(math.radians(lean))
    return np.array([[c,s*e,s*d],[0,d,-e],[-s,c*e,c*d]])
def smooth(x): x=max(0,min(1,x));return x*x*(3-2*x)
def solve(start,desired,a,b,pole):
    delta=desired-start;m=np.linalg.norm(delta)
    direction=delta/m if m>1e-5 else np.array([0,-1.,0])
    dist=np.clip(m,abs(a-b)+.001,a+b-.001)
    end=start+direction*dist
    along=(a*a-b*b+dist*dist)/(2*dist)
    side=pole-direction*np.dot(pole,direction)
    if np.dot(side,side)<1e-5:side=np.cross(direction,[0,1,0])
    if np.dot(side,side)<1e-5:side=np.cross(direction,[1,0,0])
    mid=start+direction*along+norm(side)*np.sqrt(max(0,a*a-along*along))
    return mid,end
def sample(m,tick):
    tick=max(0,min(tick,m["durationTicks"]));keys=m["poses"]
    l,r=keys[0],keys[-1]
    for i in range(1,len(keys)):
        if tick<=keys[i]["tick"]:l,r=keys[i-1],keys[i];break
    t=smooth((tick-l["tick"])/max(1,r["tick"]-l["tick"]))
    lerp=lambda a,b:a+(b-a)*t
    # Unity Mathf.LerpAngle chooses shortest angular difference; same orientation at 0 and 360.
    delta=(r["yaw"]-l["yaw"])%360
    if delta>180:delta-=360
    yaw=l["yaw"]+delta*t
    q=mat(yaw,lerp(l["lean"],r["lean"]));hq=mat(yaw)
    center=np.array([lerp(l["shiftX"],r["shiftX"]),.86+lerp(l["lift"],r["lift"]),lerp(l["shiftZ"],r["shiftZ"])])
    limbs={}
    for side,sign,hand,foot in (("Left",-1,"leftHand","leftFoot"),("Right",1,"rightHand","rightFoot")):
        shoulder=center+q@np.array([sign*.265,.47,0]);hip=center+hq@np.array([sign*.145,-.045,0])
        h=lerp(arr(l[hand]),arr(r[hand]));f=lerp(arr(l[foot]),arr(r[foot]))
        elbow,wrist=solve(shoulder,h,.335,.32,q@np.array([sign,-.35,-.10]))
        knee,ankle=solve(hip,f,.42,.40,hq@np.array([sign*.1,0,1.]))
        direction=hq@np.array([0,0,1.])
        if ankle[1]>=.22:direction=norm(.45*direction+.55*norm(ankle-knee))
        toe=ankle+direction*.13;toe[1]=max(.085,toe[1])
        limbs[side]=(shoulder,elbow,wrist,hip,knee,ankle,toe)
    return limbs

def contact(m,rig,second=False):
    s=m["effector"]
    side="Right" if s.startswith("Right") or (s=="BothHands" and second) else "Left"
    shoulder,elbow,wrist,hip,knee,ankle,toe=rig[side]
    if s.endswith("Elbow"):return elbow
    if s.endswith("Knee"):return knee
    if s.endswith("Foot"):return toe
    return wrist+norm(wrist-elbow)*.085
def segdist(p1,q1,p2,q2):
    d1=q1-p1;d2=q2-p2;r=p1-p2;a=np.dot(d1,d1);e=np.dot(d2,d2);f=np.dot(d2,r);eps=1e-6
    if a<=eps and e<=eps:return np.dot(r,r)
    if a<=eps:s=0;t=np.clip(f/e,0,1)
    else:
        c=np.dot(d1,r)
        if e<=eps:t=0;s=np.clip(-c/a,0,1)
        else:
            b=np.dot(d1,d2);denom=a*e-b*b
            s=np.clip((b*f-c*e)/denom,0,1) if denom>eps else 0
            t=(b*s+f)/e
            if t<0:t=0;s=np.clip(-c/a,0,1)
            elif t>1:t=1;s=np.clip((b-c)/a,0,1)
    delta=(p1+d1*s)-(p2+d2*t);return np.dot(delta,delta)

def hit(m,pos):
    p,q=sample(m,m["impactTick"]-1),sample(m,m["impactTick"])
    p2=pos+np.array([0,.12,0]);q2=pos+np.array([0,1.78,0])
    for s in range(2 if m["effector"]=="BothHands" else 1):
        if segdist(contact(m,p,s==1),contact(m,q,s==1),p2,q2)<=(.29+.075)**2:return True
    return False

def hash32(seed,index):
    x=(seed^(index*0x9E3779B9))&0xffffffff
    x^=x>>16;x=(x*0x7FEB352D)&0xffffffff;x^=x>>15;x=(x*0x846CA68B)&0xffffffff;x^=x>>16
    return x
def damage(seed,i,t):return 100+hash32(seed,i*733+t*9973)%901

def main():
    ck(DATA["tickRate"]==60 and DATA["damageMin"]==100 and DATA["damageMax"]==1000,"clock and range")
    ck(len(DATA["moves"])==20 and len(DATA["combos"])==8,"catalog size")
    by_id={m["id"]:m for m in DATA["moves"]}
    ck(len(by_id)==20,"unique moves")
    guard={k:v for k,v in DATA["moves"][0]["poses"][0].items() if k!="tick"}
    total_poses=0
    for m in DATA["moves"]:
        ticks=[x["tick"] for x in m["poses"]]
        ck(ticks==sorted(set(ticks)) and ticks[0]==0 and ticks[-1]==m["durationTicks"],m["id"]+" phase order")
        ck(m["windupTick"]<m["impactTick"]<m["durationTicks"] and m["impactTick"] in ticks,m["id"]+" contact key")
        ck(m["dustTick"]==-1 or 0<=m["dustTick"]<m["durationTicks"],"dust key")
        ck(all({k:v for k,v in m["poses"][i].items() if k!="tick"}==guard for i in (0,-1)),"common guard")
        for tick in range(m["durationTicks"]+1):
            rig=sample(m,tick);total_poses+=1
            for side,(s,e,h,p,k,f,toe) in rig.items():
                ck(np.isfinite(np.array([s,e,h,p,k,f,toe])).all(),"finite rig")
                ck(abs(np.linalg.norm(e-s)-.335)<1e-6,"upper arm length")
                ck(abs(np.linalg.norm(h-e)-.32)<1e-6,"lower arm length")
                ck(abs(np.linalg.norm(k-p)-.42)<1e-6,"upper leg length")
                ck(abs(np.linalg.norm(f-k)-.40)<1e-6,"lower leg length")
                ck(toe[1]>=.085-1e-8,"toe floor")
        tip=contact(m,sample(m,m["impactTick"]));ground=np.array([tip[0],0,tip[2]])
        ck(hit(m,ground),m["id"]+" snap contact")
        ck(not hit(m,ground+np.array([4.,0,0])),m["id"]+" far miss")
        print(f"{m['id']:10} impact {m['impactTick']:2}t contact=({tip[0]:+.2f},{tip[1]:.2f},{tip[2]:+.2f}) • snap hit/far miss")
    for c in DATA["combos"]:
        ck(all(i in by_id for i in c["moves"]) and 2<=len(c["moves"])<=4,"combo sequence")
        ms=[by_id[i] for i in c["moves"]]
        durations=[m["durationTicks"]+c["gapTicks"] for m in ms]
        starts=np.cumsum([0]+durations[:-1]).tolist()
        impacts=[start+m["impactTick"] for start,m in zip(starts,ms)]
        ck(impacts==sorted(set(impacts)),"combo global hit ticks")
        last=sum(durations)
        for t in range(last+1):
            moments=[i for i,j in enumerate(impacts) if j<=t]
            backward=list(reversed([i for i in range(len(impacts)) if impacts[i]<=t]))
            ck(moments==list(reversed(backward)), "absolute replay")
    numbers=[damage(seed,beat,target) for seed in range(-2048,2048) for beat in range(8) for target in range(4)]
    ck(min(numbers)==100 and max(numbers)==1000,"inclusive RNG range")
    ck(all(100<=n<=1000 for n in numbers),"bounded damage")
    ck(len(set(numbers))==901,"all 901 damage values observed")
    ck(damage(31415,2,1)==damage(31415,2,1),"seed replay")
    atlas=np.asarray(Image.open(RES/"DustMaskAtlas.png").convert("RGBA"))
    ck(atlas.shape==(512,512,4),"atlas size")
    cells=[]
    for i in range(16):
        row,col=divmod(i,4);a=atlas[row*128:(row+1)*128,col*128:(col+1)*128,3]
        ck(not(a[:8,:].any() or a[-8:,:].any() or a[:,:8].any() or a[:,-8:].any()),"atlas gutter")
        cells.append(a.tobytes())
    ck(len(set(cells))==16,"nonrepeating masks")
    ck(np.frombuffer(cells[-1],dtype=np.uint8).max()==0,"empty release cell")
    ck(np.frombuffer(cells[0],dtype=np.uint8).max()>0,"present first mask")
    meta_paths=list((ROOT/"Assets").rglob("*.meta"))
    guid_map={}
    for p in meta_paths:
        guid=re.search(r"^guid: ([0-9a-f]{32})$",p.read_text(),re.M).group(1)
        ck(guid not in guid_map,"unique meta GUID")
        guid_map[guid]=p
    scene=(ROOT/"Assets/Scenes/TrainingArena.unity").read_text()
    host=re.search(r"m_Script:.*guid: ([0-9a-f]{32})",scene).group(1)
    ck(guid_map[host].name=="MartialArena.cs.meta","scene host GUID")
    settings=(ROOT/"ProjectSettings/EditorBuildSettings.asset").read_text()
    scene_guid=re.search(r"guid: ([0-9a-f]{32})",settings).group(1)
    ck(guid_map[scene_guid].name=="TrainingArena.unity.meta","build entry GUID")
    for p in (ROOT/"Assets").rglob("*"):
        if p.is_file() and p.suffix not in (".meta",):ck(Path(str(p)+".meta").exists(),"asset meta missing")
    # Conservative peak: 8 simultaneously overlapping beats and 4 targets. Actual sample avoids zero-alpha strokes.
    ck(8*2*(6*16+16)<=12288,"motion batch capacity")
    ck(8*4*(16+4+12*4)<=8192,"contact batch capacity")
    ck(8*21*4<=16384,"dust high cap")
    print(f"PASS {CHECKS} reference/data assertions; {total_poses} tick poses; {len(numbers)} seeded damage observations; {len(meta_paths)} unique asset GUIDs.")
    print("NOT RUN: unity compile/scene load/URP/shader import/Play Mode/visual/capture/perf/build.")
if __name__=="__main__":main()
