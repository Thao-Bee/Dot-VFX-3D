using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuTienLab
{
    internal sealed class FxMesh
    {
        readonly Mesh mesh;
        readonly GameObject obj;
        readonly List<Vector3> v;
        readonly List<Vector2> uv;
        readonly List<Color> color;
        readonly List<int> ind;
        readonly int storage;
        int cap;
        public int VertexCount=>v.Count;
        public int Dropped{get;private set;}

        public FxMesh(string name,Material m,Transform parent,int max)
        {
            storage=cap=max;obj=new GameObject(name);obj.transform.SetParent(parent,false);
            mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt16};mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            v=new List<Vector3>(max);uv=new List<Vector2>(max);color=new List<Color>(max);ind=new List<int>(max*3);
        }
        public void Begin(int max){cap=Mathf.Min(storage,max);v.Clear();uv.Clear();color.Clear();ind.Clear();Dropped=0;}
        bool Reserve(int count){if(v.Count+count<=cap)return true;Dropped++;return false;}
        void Vertex(Vector3 p,Vector2 u,Color c){v.Add(p);uv.Add(u);color.Add(c);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color c0,Color c1,Vector2 lo,Vector2 hi)
        {
            int i=v.Count;
            Vertex(a,new Vector2(lo.x,lo.y),c0);Vertex(b,new Vector2(lo.x,hi.y),c0);
            Vertex(c,new Vector2(hi.x,lo.y),c1);Vertex(d,new Vector2(hi.x,hi.y),c1);
            ind.Add(i);ind.Add(i+2);ind.Add(i+1);ind.Add(i+1);ind.Add(i+2);ind.Add(i+3);
        }
        // A real four-faced tapered volume; secondary ink/white strokes are separately colored.
        public void Stroke(Vector3 a,Vector3 b,float wa,float wb,Color c0,Color c1)
        {
            Vector3 d=b-a;
            if(d.sqrMagnitude<1e-7f || Mathf.Max(c0.a,c1.a)<.001f || !Reserve(16))return;
            d.Normalize();Vector3 side=Vector3.Cross(d,Vector3.up);
            if(side.sqrMagnitude<1e-6f)side=Vector3.Cross(d,Vector3.right);
            side.Normalize();Vector3 up=Vector3.Cross(d,side).normalized;
            for(int i=0;i<4;i++)
            {
                float p=i*Mathf.PI*.5f,q=(i+1)*Mathf.PI*.5f;
                Vector3 s=side*Mathf.Cos(p)+up*Mathf.Sin(p),t=side*Mathf.Cos(q)+up*Mathf.Sin(q);
                Quad(a+s*wa,a+t*wa,b+s*wb,b+t*wb,c0,c1,Vector2.zero,Vector2.one);
            }
        }
        public void Line(Vector3 a,Vector3 b,float wa,float wb,Color c0,Color c1,Vector3 camForward)
        {
            if((b-a).sqrMagnitude<1e-7f || Mathf.Max(c0.a,c1.a)<.001f || !Reserve(4))return;
            Vector3 s=Vector3.Cross(b-a,camForward);
            if(s.sqrMagnitude<1e-6f)s=Vector3.Cross(b-a,Vector3.up);
            if(s.sqrMagnitude<1e-6f)s=Vector3.Cross(b-a,Vector3.right);s.Normalize();
            Quad(a-s*wa,a+s*wa,b-s*wb,b+s*wb,c0,c1,Vector2.zero,Vector2.one);
        }
        public void Dust(Vector3 pos,float width,float height,Vector3 right,Vector3 up,Color c,int frame)
        {
            if(c.a<.001f || width<.001f || height<.001f || !Reserve(4))return;
            frame=Mathf.Clamp(frame,0,15);
            // Source PNG is row-major TOP-left, Unity UVs use bottom-left. Each 128px cell has 8px blank gutters.
            int column=frame%4,row=3-frame/4;
            float loX=(column*128+8.5f)/512f,hiX=(column*128+119.5f)/512f;
            float loY=(row*128+8.5f)/512f,hiY=(row*128+119.5f)/512f;
            Vector3 x=right*width*.5f,y=up*height*.5f;
            Quad(pos-x-y,pos-x+y,pos+x-y,pos+x+y,c,c,new Vector2(loX,loY),new Vector2(hiX,hiY));
        }
        public void Flush()
        {
            mesh.Clear(false);if(v.Count==0)return;
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(color);mesh.SetTriangles(ind,0,false);
            mesh.bounds=new Bounds(new Vector3(0,4,0),new Vector3(54,20,54));
        }
        public void Dispose(){if(mesh!=null)Object.Destroy(mesh);if(obj!=null)Object.Destroy(obj);}
    }

    internal sealed class MartialFx
    {
        public const int CoreCap=12288,AccentCap=8192,DustCap=16384;
        readonly FxMesh core,accent,dust;
        readonly Material coreMaterial,accentMaterial,dustMaterial;
        public int CoreVertices=>core.VertexCount+accent.VertexCount;
        public int DustVertices=>dust.VertexCount;
        public int CoreDropped=>core.Dropped+accent.Dropped;
        public int DustDropped=>dust.Dropped;
        public MartialFx(Transform root,Shader shader,Texture2D atlas)
        {
            coreMaterial=Mat(shader,"Mortal core",false,3000,null);
            accentMaterial=Mat(shader,"Mortal accents",false,3001,null);
            dustMaterial=Mat(shader,"Dust atlas",true,3000,atlas);
            core=new FxMesh("3D motion",coreMaterial,root,CoreCap);
            accent=new FxMesh("Contact accents",accentMaterial,root,AccentCap);
            dust=new FxMesh("Ground dust pool",dustMaterial,root,DustCap);
        }
        static Material Mat(Shader s,string name,bool atlas,int q,Texture tex)
        {
            var m=new Material(s){name=name,renderQueue=q};
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_AtlasMode",atlas?1:0);
            if(tex!=null)m.SetTexture("_MaskAtlas",tex);return m;
        }
        public void Sample(Sequence seq,int tick,int seed,CastAnchor anchor,HitInfo[] hits,int hitCount,Camera cam,FxQuality quality,
            bool enabled,int layerMask)
        {
            core.Begin(CoreCap);accent.Begin(AccentCap);dust.Begin(quality==FxQuality.Low?4096:quality==FxQuality.Medium?8192:DustCap);
            if(enabled && tick>=0 && tick<seq.Duration)
            {
                for(int i=0;i<seq.Moves.Length;i++)
                {
                    var m=seq.Moves[i];int local=tick-seq.Starts[i];
                    if((layerMask&1)!=0)Motion(m,local,anchor,cam,seed+i*83);
                    if((layerMask&4)!=0 && m.dustTick>=0)Ground(m,local-m.dustTick,anchor,cam,seed+i*931,quality);
                }
                for(int i=0;i<hitCount;i++)
                {
                    var h=hits[i];
                    if(h.Hit && (layerMask&2)!=0)Contact(h,tick-h.Tick,seq.Moves[h.MoveIndex],cam,seed+i*161,quality);
                }
            }
            core.Flush();accent.Flush();dust.Flush();
        }

        void Motion(MoveDef m,int tick,CastAnchor anchor,Camera cam,int seed)
        {
            int from=m.impactTick-5,to=m.impactTick+7;
            if(tick<from || tick>to)return;
            float tail=tick<=m.impactTick?1f:LabMath.Fade(tick-m.impactTick,8f);
            int last=Mathf.Min(tick,m.impactTick+3),first=Mathf.Max(m.windupTick,last-6);
            int hands=m.effector=="BothHands"?2:1;
            float width=(.027f+.060f*m.power)*(m.family=="Kicks"?1.25f:1f);
            for(int k=0;k<hands;k++)
            {
                for(int t=first+1;t<=last;t++)
                {
                    Vector3 a=anchor.Point(PoseSolver.Sample(m,t-1).Contact(m.effector,k==1));
                    Vector3 b=anchor.Point(PoseSolver.Sample(m,t).Contact(m.effector,k==1));
                    float p=(float)(t-first)/Mathf.Max(1,last-first);
                    core.Stroke(a,b,width*.68f*p,width*.95f*p,
                        ArenaPalette.Alpha(ArenaPalette.Ink,tail*p*.58f),
                        ArenaPalette.Alpha(ArenaPalette.Impact,tail*p*.69f));
                    if(t==last)
                        core.Stroke(a,b,width*.38f,width*.14f,
                            ArenaPalette.Alpha(ArenaPalette.Impact,tail*.60f),ArenaPalette.Alpha(ArenaPalette.Impact,0f));
                }
            }
        }

        void Contact(HitInfo hit,int age,MoveDef m,Camera cam,int seed,FxQuality quality)
        {
            if(age<0||age>34)return;
            Vector3 dir=hit.Direction.sqrMagnitude<1e-5f?cam.transform.right:hit.Direction.normalized;
            Vector3 center=hit.Contact;
            float size=.16f+.28f*m.power;
            // One localized contact cut, then a small darker pressure shape. No full-screen flash, no elemental color.
            if(age<=7)
            {
                float a=LabMath.Fade(age,8f);
                accent.Stroke(center-dir*size*.5f,center+dir*size, size*.35f,size*.045f,
                    ArenaPalette.Alpha(ArenaPalette.Impact,a),ArenaPalette.Alpha(ArenaPalette.Accent,a*.1f));
                accent.Line(center-Vector3.up*size*.45f,center+Vector3.up*size*.8f,size*.20f,size*.02f,
                    ArenaPalette.Alpha(ArenaPalette.Ink,a*.8f),ArenaPalette.Alpha(ArenaPalette.Impact,a*.6f),cam.transform.forward);
            }
            int n=quality==FxQuality.Low?4:quality==FxQuality.Medium?7:12;
            for(int k=0;k<n;k++)
            {
                float angle=LabMath.Noise(seed,k)*Mathf.PI*2f;
                Vector3 drift=(dir*.72f+cam.transform.right*Mathf.Cos(angle)*.55f+Vector3.up*Mathf.Sin(angle)*.55f).normalized;
                float delay=LabMath.Noise(seed,k+1000)*3f,p=(age-delay)/24f;
                if(p<0||p>=1)continue;
                float life=1f-LabMath.Smooth(p);
                float velocity=.4f+1.2f*LabMath.Noise(seed,k+2000);
                Vector3 tip=center+drift*(.03f+velocity*p*(.6f+.4f*m.power))-Vector3.up*(.15f*p*p);
                accent.Line(tip-drift*(.12f*(1-p)),tip,.016f*life,.006f, ArenaPalette.Alpha(ArenaPalette.Wood,life*.55f),
                    ArenaPalette.Alpha(ArenaPalette.Impact,life*.82f),cam.transform.forward);
            }
        }

        void Ground(MoveDef m,int age,CastAnchor anchor,Camera cam,int seed,FxQuality quality)
        {
            if(age<0||age>=48)return;
            RigPose pose=PoseSolver.Sample(m,m.dustTick);
            Vector3 l=pose.LeftToe,r=pose.RightToe;
            // Use the lower foot at the authored contact/landing key. Offset from a real support position.
            Vector3 ground=anchor.Point(l.y<=r.y?l:r);ground.y=.065f;
            Vector3 forward=anchor.Dir(Vector3.forward),right=cam.transform.right,up=cam.transform.up;
            int count=quality==FxQuality.Low?5:quality==FxQuality.Medium?10:17;
            if(m.style=="Sweep"||m.style=="Burst")count+=quality==FxQuality.Low?2:4;
            for(int i=0;i<count;i++)
            {
                float delay=LabMath.Noise(seed,i+89)*9f,p=(age-delay)/(46f-delay);
                if(p<0f||p>=1f)continue;
                float angle=LabMath.Noise(seed,i+17)*2f*Mathf.PI;
                Vector3 d=(new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) - forward*.24f).normalized;
                float distance=(1f+.9f*m.power)*Mathf.Lerp(.30f,1f,LabMath.Noise(seed,i+55))*(1f-Mathf.Pow(1f-p,2.2f));
                float height=.07f+Mathf.Sin(p*Mathf.PI)*(.12f+.18f*m.power)*LabMath.Noise(seed,i+33);
                Vector3 pos=ground+d*distance+Vector3.up*height;
                float width=Mathf.Lerp(.14f,.63f,LabMath.Smooth(p))*(.65f+.42f*LabMath.Noise(seed,i+123));
                float opacity=LabMath.Fade(p,1f)*.57f;
                dust.Dust(pos,width,width*.62f,right,up,ArenaPalette.Alpha(ArenaPalette.Dust,opacity),Mathf.Min(15,Mathf.FloorToInt(p*16f)));
            }
        }

        public void Dispose()
        {core.Dispose();accent.Dispose();dust.Dispose();Object.Destroy(coreMaterial);Object.Destroy(accentMaterial);Object.Destroy(dustMaterial);}
    }
}
