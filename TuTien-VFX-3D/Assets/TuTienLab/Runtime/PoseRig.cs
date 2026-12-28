using UnityEngine;

namespace TuTienLab
{
    public struct RigPose
    {
        public Vector3 Pelvis,Chest,Neck,Head;
        public Quaternion Torso;
        public Vector3 LS,LE,LH,RS,RE,RH,LP,LK,LF,RP,RK,RF;
        public Vector3 LeftToe, RightToe;
        public Vector3 Contact(string effector,bool second=false)
        {
            switch(effector)
            {
                case "LeftHand":return LH+(LH-LE).normalized*.085f;
                case "RightHand":return RH+(RH-RE).normalized*.085f;
                case "BothHands":return second?RH+(RH-RE).normalized*.085f:LH+(LH-LE).normalized*.085f;
                case "LeftElbow":return LE;
                case "RightElbow":return RE;
                case "RightKnee":return RK;
                case "LeftKnee":return LK;
                case "LeftFoot":return LeftToe;
                case "RightFoot":return RightToe;
                default:return Chest;
            }
        }
    }

    public static class PoseSolver
    {
        public const float UpperArm=.335f,LowerArm=.32f,UpperLeg=.42f,LowerLeg=.40f;
        public static RigPose Sample(MoveDef move,int tick)
        {
            tick=Mathf.Clamp(tick,0,move.durationTicks);
            PoseKey l=move.poses[0],r=move.poses[move.poses.Length-1];
            for(int i=1;i<move.poses.Length;i++)
                if(tick<=move.poses[i].tick){l=move.poses[i-1];r=move.poses[i];break;}
            float t=LabMath.Smooth((float)(tick-l.tick)/Mathf.Max(1,r.tick-l.tick));
            // Explicit yaw can exceed one revolution's halfway point; use authored continuous angular path.
            float yaw=Mathf.LerpAngle(l.yaw,r.yaw,t),lean=Mathf.Lerp(l.lean,r.lean,t);
            Vector3 center=new Vector3(Mathf.Lerp(l.shiftX,r.shiftX,t),.86f+Mathf.Lerp(l.lift,r.lift,t),Mathf.Lerp(l.shiftZ,r.shiftZ,t));
            Quaternion q=Quaternion.Euler(lean,yaw,0f),hipQ=Quaternion.Euler(0f,yaw,0f);
            var p=new RigPose {
                Pelvis=center,Torso=q,Chest=center+q*new Vector3(0,.29f,0),
                Neck=center+q*new Vector3(0,.56f,0),Head=center+q*new Vector3(0,.76f,0),
                LS=center+q*new Vector3(-.265f,.47f,0),RS=center+q*new Vector3(.265f,.47f,0),
                LP=center+hipQ*new Vector3(-.145f,-.045f,0),RP=center+hipQ*new Vector3(.145f,-.045f,0)
            };
            Vector3 lh=Vector3.Lerp(l.leftHand.V,r.leftHand.V,t),rh=Vector3.Lerp(l.rightHand.V,r.rightHand.V,t);
            Vector3 lf=Vector3.Lerp(l.leftFoot.V,r.leftFoot.V,t),rf=Vector3.Lerp(l.rightFoot.V,r.rightFoot.V,t);
            Solve(p.LS,lh,UpperArm,LowerArm,q*new Vector3(-1,-.35f,-.10f),out p.LE,out p.LH);
            Solve(p.RS,rh,UpperArm,LowerArm,q*new Vector3(1,-.35f,-.10f),out p.RE,out p.RH);
            Solve(p.LP,lf,UpperLeg,LowerLeg,hipQ*new Vector3(-.10f,0,1),out p.LK,out p.LF);
            Solve(p.RP,rf,UpperLeg,LowerLeg,hipQ*new Vector3(.10f,0,1),out p.RK,out p.RF);
            // Foot near floor points along stance; raised foot follows its shin extension with moderated pitch.
            p.LeftToe=Toe(p.LF,p.LK,hipQ*Vector3.forward);
            p.RightToe=Toe(p.RF,p.RK,hipQ*Vector3.forward);
            return p;
        }

        static Vector3 Toe(Vector3 foot,Vector3 knee,Vector3 forward)
        {
            Vector3 dir=foot.y<.22f?forward:Vector3.Lerp(forward,(foot-knee).normalized,.55f).normalized;
            Vector3 result=foot+dir*.13f; result.y=Mathf.Max(.085f,result.y);return result;
        }

        // Analytic 2-bone IK: fixed segment lengths and a chosen elbow/knee plane.
        // This is a rig preview, not humanoid retargeting.
        public static void Solve(Vector3 start,Vector3 desired,float a,float b,Vector3 pole,out Vector3 mid,out Vector3 end)
        {
            Vector3 direction=desired-start;
            float magnitude=direction.magnitude;
            if(magnitude<1e-5f)direction=Vector3.down;
            else direction/=magnitude;
            float dist=Mathf.Clamp(magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            end=start+direction*dist;
            float along=(a*a-b*b+dist*dist)/(2f*dist);
            float perpendicular=Mathf.Sqrt(Mathf.Max(0f,a*a-along*along));
            Vector3 side=pole-direction*Vector3.Dot(pole,direction);
            if(side.sqrMagnitude<1e-5f)side=Vector3.Cross(direction,Vector3.up);
            if(side.sqrMagnitude<1e-5f)side=Vector3.Cross(direction,Vector3.right);
            mid=start+direction*along+side.normalized*perpendicular;
        }
    }

    // Visible preview skeleton entirely separate from combat state and target hit test.
    internal sealed class PuppetRig
    {
        public readonly Transform Root;
        readonly Transform pelvis,torso,head,face,upperL,lowerL,upperR,lowerR,handL,handR;
        readonly Transform thighL,shinL,thighR,shinR,footL,footR,jointLE,jointRE,jointLK,jointRK;
        readonly bool target;

        public PuppetRig(string name,Transform parent,Material body,Material dark,Material trim,bool target=false)
        {
            this.target=target;Root=new GameObject(name).transform;Root.SetParent(parent,false);
            pelvis=Primitive("Pelvis",PrimitiveType.Capsule,body);
            torso=Primitive("Chest",PrimitiveType.Capsule,body);
            head=Primitive("Head",PrimitiveType.Sphere,dark);
            face=Primitive("Face - front marker",PrimitiveType.Cube,trim);
            upperL=Primitive("L upper arm",PrimitiveType.Capsule,body);lowerL=Primitive("L forearm",PrimitiveType.Capsule,body);
            upperR=Primitive("R upper arm",PrimitiveType.Capsule,body);lowerR=Primitive("R forearm",PrimitiveType.Capsule,body);
            handL=Primitive("L fist",PrimitiveType.Sphere,trim);handR=Primitive("R fist",PrimitiveType.Sphere,trim);
            thighL=Primitive("L thigh",PrimitiveType.Capsule,body);shinL=Primitive("L shin",PrimitiveType.Capsule,body);
            thighR=Primitive("R thigh",PrimitiveType.Capsule,body);shinR=Primitive("R shin",PrimitiveType.Capsule,body);
            footL=Primitive("L foot",PrimitiveType.Cube,dark);footR=Primitive("R foot",PrimitiveType.Cube,dark);
            jointLE=Primitive("L elbow",PrimitiveType.Sphere,dark);jointRE=Primitive("R elbow",PrimitiveType.Sphere,dark);
            jointLK=Primitive("L knee",PrimitiveType.Sphere,dark);jointRK=Primitive("R knee",PrimitiveType.Sphere,dark);
        }

        Transform Primitive(string name,PrimitiveType type,Material material)
        {
            var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(Root,false);
            o.GetComponent<Renderer>().sharedMaterial=material;
            var c=o.GetComponent<Collider>();if(c!=null)c.enabled=false;
            return o.transform;
        }

        static void Shape(Transform t,Vector3 p,Vector3 scale,Quaternion rotation)
        {t.localPosition=p;t.localRotation=rotation;t.localScale=scale;}
        static void Segment(Transform t,Vector3 a,Vector3 b,float thickness)
        {
            Vector3 d=b-a;
            Shape(t,(a+b)*.5f,new Vector3(thickness,d.magnitude*.5f,thickness),
                d.sqrMagnitude>1e-6f?Quaternion.FromToRotation(Vector3.up,d):Quaternion.identity);
        }
        static void Joint(Transform t,Vector3 p,float diameter)=>Shape(t,p,Vector3.one*diameter,Quaternion.identity);
        static void Foot(Transform t,Vector3 ankle,Vector3 toe)
        {
            Vector3 d=toe-ankle;
            Quaternion q=d.sqrMagnitude>1e-5f?Quaternion.LookRotation(d,Vector3.up):Quaternion.identity;
            Shape(t,(ankle+toe)*.5f,new Vector3(.15f,.10f,.23f),q);
        }

        public void Apply(RigPose p,CastAnchor anchor)
        {
            Root.position=anchor.Origin;Root.rotation=anchor.Rotation;
            Shape(pelvis,p.Pelvis,new Vector3(.39f,.13f,.26f),p.Torso);
            Shape(torso,p.Chest,new Vector3(.49f,.29f,.29f),p.Torso);
            Shape(head,p.Head,new Vector3(.33f,.36f,.31f),p.Torso);
            Shape(face,p.Head+p.Torso*new Vector3(0,.055f,.151f),new Vector3(.18f,.057f,.045f),p.Torso);
            Segment(upperL,p.LS,p.LE,.14f);Segment(lowerL,p.LE,p.LH,.118f);
            Segment(upperR,p.RS,p.RE,.14f);Segment(lowerR,p.RE,p.RH,.118f);
            Joint(handL,p.LH,.15f);Joint(handR,p.RH,.15f);
            Joint(jointLE,p.LE,.153f);Joint(jointRE,p.RE,.153f);
            Segment(thighL,p.LP,p.LK,.187f);Segment(shinL,p.LK,p.LF,.155f);
            Segment(thighR,p.RP,p.RK,.187f);Segment(shinR,p.RK,p.RF,.155f);
            Joint(jointLK,p.LK,.18f);Joint(jointRK,p.RK,.18f);
            Foot(footL,p.LF,p.LeftToe);Foot(footR,p.RF,p.RightToe);
        }
    }
}
