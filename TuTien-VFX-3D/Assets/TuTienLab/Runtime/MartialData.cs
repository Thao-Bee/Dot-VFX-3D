using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTienLab
{
    [Serializable] public sealed class Point3
    {
        public float x, y, z;
        public Vector3 V => new Vector3(x, y, z);
    }

    [Serializable] public sealed class PoseKey
    {
        public int tick;
        public float yaw, lean, lift, shiftX, shiftZ;
        public Point3 leftHand, rightHand, leftFoot, rightFoot;
    }

    [Serializable] public sealed class MoveDef
    {
        public string id, name, family, effector, style;
        public int durationTicks, impactTick, windupTick, dustTick;
        public float power;
        public PoseKey[] poses;
    }

    [Serializable] public sealed class ComboDef
    {
        public string id, name;
        public string[] moves;
        public int gapTicks;
    }

    public enum FxQuality { Low, Medium, High }
    public enum LabView { Shoulder, Side, High, Reverse, Wide }

    [Serializable] public sealed class MartialCatalog
    {
        public const int TickRate = 60;
        public int version, tickRate, damageMin, damageMax;
        public MoveDef[] moves;
        public ComboDef[] combos;
        Dictionary<string, MoveDef> byId;

        public static MartialCatalog Read(TextAsset file)
        {
            if (file == null) throw new InvalidOperationException("MartialCatalog is required.");
            var c = JsonUtility.FromJson<MartialCatalog>(file.text);
            if (c == null) throw new InvalidOperationException("Catalog JSON invalid.");
            c.Validate();
            return c;
        }

        public void Validate()
        {
            Require(version == 2 && tickRate == TickRate && damageMin == 100 && damageMax == 1000,
                "Catalog version/tick rate/damage range");
            Require(moves != null && moves.Length > 0, "No moves");
            byId = new Dictionary<string, MoveDef>(StringComparer.Ordinal);
            var effectors = new HashSet<string> {"LeftHand","RightHand","BothHands","LeftElbow","RightElbow","LeftKnee","RightKnee","LeftFoot","RightFoot"};
            var styles = new HashSet<string> {"Straight","Hook","Rise","Down","Sweep","Burst"};
            foreach (var m in moves)
            {
                Require(m != null && !string.IsNullOrWhiteSpace(m.id) && !byId.ContainsKey(m.id), "Duplicate/missing move ID");
                Require(!string.IsNullOrWhiteSpace(m.name) && !string.IsNullOrWhiteSpace(m.family), m.id + " label");
                Require(m.durationTicks > m.impactTick + 5 && m.durationTicks <= 180 &&
                    m.windupTick > 0 && m.windupTick < m.impactTick - 3, m.id + " phase clock");
                Require(m.dustTick == -1 || (m.dustTick >= 0 && m.dustTick < m.durationTicks), m.id + " dust tick");
                Require(m.power >= 0f && m.power <= 1f && effectors.Contains(m.effector) && styles.Contains(m.style),
                    m.id + " recipe");
                Require(m.poses != null && m.poses.Length >= 4 && m.poses[0].tick == 0 &&
                    m.poses[m.poses.Length - 1].tick == m.durationTicks, m.id + " pose range");
                int last = -1;
                bool contact = false;
                foreach (var k in m.poses)
                {
                    Require(k != null && k.tick > last && k.tick <= m.durationTicks, m.id + " pose keys");
                    foreach (var p in new[] {k.leftHand,k.rightHand,k.leftFoot,k.rightFoot})
                        Require(p != null && Finite(p.x) && Finite(p.y) && Finite(p.z) &&
                            Mathf.Abs(p.x) <= 2f && p.y >= 0f && p.y <= 3f && Mathf.Abs(p.z) <= 3f, m.id + " keypoint");
                    Require(Finite(k.yaw) && Finite(k.lean) && Finite(k.lift) && Finite(k.shiftX) && Finite(k.shiftZ), m.id + " body");
                    contact |= k.tick == m.impactTick;
                    last = k.tick;
                }
                Require(contact && SameGuard(m.poses[0], m.poses[m.poses.Length - 1]), m.id + " exact contact and common guard");
                byId.Add(m.id, m);
            }
            Require(combos != null && combos.Length > 0, "No combos");
            var ids = new HashSet<string>();
            foreach (var combo in combos)
            {
                Require(combo != null && !string.IsNullOrEmpty(combo.id) && ids.Add(combo.id) &&
                    combo.moves != null && combo.moves.Length >= 2 && combo.moves.Length <= 8 &&
                    combo.gapTicks >= 0 && combo.gapTicks <= 10, "Invalid combo");
                foreach (string id in combo.moves) Require(byId.ContainsKey(id), combo.id + " missing move " + id);
            }
        }

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
        static bool SameGuard(PoseKey a, PoseKey b) =>
            (a.leftHand.V-b.leftHand.V).sqrMagnitude < 1e-6f && (a.rightHand.V-b.rightHand.V).sqrMagnitude < 1e-6f &&
            (a.leftFoot.V-b.leftFoot.V).sqrMagnitude < 1e-6f && (a.rightFoot.V-b.rightFoot.V).sqrMagnitude < 1e-6f &&
            Mathf.Abs(a.lift-b.lift)+Mathf.Abs(a.yaw-b.yaw)+Mathf.Abs(a.lean-b.lean)+
            Mathf.Abs(a.shiftX-b.shiftX)+Mathf.Abs(a.shiftZ-b.shiftZ) < 1e-4f;
        static void Require(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
        public MoveDef Find(string id) => byId[id];
    }

    public sealed class Sequence
    {
        public readonly string Id, Name;
        public readonly MoveDef[] Moves;
        public readonly int[] Starts;
        public readonly int Duration;
        public readonly int LastVisibleTick;
        public Sequence(string id, string name, MoveDef[] moves, int gap)
        {
            Id=id; Name=name; Moves=moves; Starts=new int[moves.Length];
            int current=0, tail=0;
            for(int i=0;i<moves.Length;i++)
            {
                Starts[i]=current;
                tail=Math.Max(tail,current+Math.Max(moves[i].impactTick+34,
                    moves[i].dustTick < 0 ? 0 : moves[i].dustTick+48));
                current+=moves[i].durationTicks+(i==moves.Length-1?0:gap);
            }
            LastVisibleTick=Math.Max(tail,current);
            Duration=LastVisibleTick+1; // reserve an explicitly empty final frame
        }
        public int ActiveIndex(int tick)
        {
            for(int i=Starts.Length-1;i>=0;i--) if(tick>=Starts[i])return i;
            return 0;
        }
        public static Sequence Single(MoveDef m)=>new Sequence(m.id,m.name,new[]{m},0);
        public static Sequence From(MartialCatalog catalog, ComboDef combo)
        {
            var moves=new MoveDef[combo.moves.Length];
            for(int i=0;i<moves.Length;i++) moves[i]=catalog.Find(combo.moves[i]);
            return new Sequence(combo.id,combo.name,moves,combo.gapTicks);
        }
    }

    public static class LabMath
    {
        public static float Smooth(float p) {p=Mathf.Clamp01(p);return p*p*(3f-2f*p);}
        public static float Fade(float t,float life)=>1f-Smooth(t/Mathf.Max(1f,life));
        public static uint Hash(int seed,int index)
        {
            unchecked
            {
                uint x=(uint)seed ^ (uint)index*0x9E3779B9u;
                x^=x>>16;x*=0x7FEB352Du;x^=x>>15;x*=0x846CA68Bu;x^=x>>16;return x;
            }
        }
        public static float Noise(int seed,int index)=>(Hash(seed,index)&0xFFFFFFu)/16777215f;
        public static int Damage(int seed,int eventIndex,int targetIndex)=>100+(int)(Hash(seed,unchecked(eventIndex*733+targetIndex*9973))%901u);

        // Squared distance between two 3D line segments; handles degenerate endpoints.
        public static float SegmentDistance(Vector3 p1,Vector3 q1,Vector3 p2,Vector3 q2)
        {
            const float eps=1e-6f;
            Vector3 d1=q1-p1,d2=q2-p2,r=p1-p2;
            float a=Vector3.Dot(d1,d1),e=Vector3.Dot(d2,d2),f=Vector3.Dot(d2,r);
            float s,t;
            if(a<=eps && e<=eps)return r.sqrMagnitude;
            if(a<=eps){s=0;t=Mathf.Clamp01(f/e);}
            else
            {
                float c=Vector3.Dot(d1,r);
                if(e<=eps){t=0;s=Mathf.Clamp01(-c/a);}
                else
                {
                    float b=Vector3.Dot(d1,d2),denom=a*e-b*b;
                    s=denom>eps?Mathf.Clamp01((b*f-c*e)/denom):0f;
                    t=(b*s+f)/e;
                    if(t<0f){t=0f;s=Mathf.Clamp01(-c/a);}
                    else if(t>1f){t=1f;s=Mathf.Clamp01((b-c)/a);}
                }
            }
            return ((p1+d1*s)-(p2+d2*t)).sqrMagnitude;
        }
    }

    public readonly struct CastAnchor
    {
        public readonly Vector3 Origin;
        public readonly Quaternion Rotation;
        public CastAnchor(Vector3 origin,Quaternion rotation){Origin=origin;Rotation=rotation;}
        public Vector3 Point(Vector3 local)=>Origin+Rotation*local;
        public Vector3 Dir(Vector3 local)=>Rotation*local;
    }

    public readonly struct HitInfo
    {
        public readonly int Tick,MoveIndex,TargetIndex,Damage;
        public readonly Vector3 Contact,Direction;
        public readonly bool Hit;
        public HitInfo(int tick,int move,int target,int damage,Vector3 contact,Vector3 direction,bool hit)
        {Tick=tick;MoveIndex=move;TargetIndex=target;Damage=damage;Contact=contact;Direction=direction;Hit=hit;}
    }
}
