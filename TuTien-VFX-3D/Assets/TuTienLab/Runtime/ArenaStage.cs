using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuTienLab
{
    public static class ArenaPalette
    {
        static Color Hex(string h){ColorUtility.TryParseHtmlString("#"+h,out Color c);return c;}
        public static readonly Color Floor=Hex("425355"), Stone=Hex("263840"), Grid=Hex("617474"), Wood=Hex("92694A"),
            Puppet=Hex("C5D1C7"), Target=Hex("8B5445"), Accent=Hex("E8CB85"), Dust=Hex("AE9573"),
            Ink=Hex("34302B"), Impact=Hex("FFF2D8"), Joint=Hex("5C7273"), Straw=Hex("C49E68"),
            Sky=Hex("24323D"), LightWarm=Hex("FFF2DC"), CoolAmbient=Hex("8EA9BE"), GroundAmbient=Hex("5A4940"),
            Panel=Hex("17252D"), PanelEdge=Hex("354B50"), White=Hex("E5EDE7"), Muted=Hex("A4B7B7"), Red=Hex("E08E72");
        public static Color Alpha(Color c,float a){c.a=Mathf.Clamp01(a);return c;}
    }

    internal sealed class TargetSlot
    {
        public readonly string Name;
        public readonly float Radius,Bottom,Top;
        public Vector3 Position;
        public readonly Transform Root;
        public readonly PuppetRig Humanoid;
        readonly Transform body;
        readonly Renderer marker;
        

        public TargetSlot(string name,int kind,Vector3 pos,Transform parent,Material bodyMat,Material jointMat,Material trim,
            Material straw,Material wood,Material markerMat,MoveDef guard)
        {
            Name=name;Position=pos;Radius=kind==2?.33f:.29f;Bottom=.12f;Top=kind==2?1.65f:1.78f;
            Root=new GameObject(name).transform;Root.SetParent(parent,false);
            body=new GameObject("Visible target").transform;body.SetParent(Root,false);
            if(kind==0)
            {
                Humanoid=new PuppetRig("Training mannequin",body,bodyMat,jointMat,trim,true);
                Humanoid.Apply(PoseSolver.Sample(guard,0),new CastAnchor(pos,Quaternion.identity));
            }
            else if(kind==1)
            {
                ArenaStage.Shape("Straw body",PrimitiveType.Capsule,body,new Vector3(0,.98f,0),new Vector3(.48f,.48f,.39f),straw);
                ArenaStage.Shape("Head wrap",PrimitiveType.Sphere,body,new Vector3(0,1.61f,0),new Vector3(.34f,.36f,.34f),wood);
                ArenaStage.Shape("Arms",PrimitiveType.Cube,body,new Vector3(0,1.37f,0),new Vector3(1.0f,.11f,.12f),wood);
                ArenaStage.Shape("Post",PrimitiveType.Cylinder,body,new Vector3(0,.40f,0),new Vector3(.12f,.4f,.12f),wood);
                for(int i=0;i<3;i++)ArenaStage.Shape("Binding",PrimitiveType.Cylinder,body,new Vector3(0,.70f+.24f*i,0),
                    new Vector3(.51f,.026f,.42f),trim);
            }
            else
            {
                ArenaStage.Shape("Post",PrimitiveType.Cylinder,body,new Vector3(0,.30f,0),new Vector3(.17f,.30f,.17f),wood);
                ArenaStage.Shape("Padded striking column",PrimitiveType.Cylinder,body,new Vector3(0,1.05f,0),new Vector3(.60f,.68f,.60f),bodyMat);
                for(int i=0;i<3;i++)ArenaStage.Shape("Target stripe",PrimitiveType.Cylinder,body,new Vector3(0,.62f+i*.45f,0),
                    new Vector3(.62f,.025f,.62f),trim);
            }
            var mark=ArenaStage.Shape("Selected target plinth",PrimitiveType.Cylinder,Root,new Vector3(0,.015f,0),
                new Vector3(.82f,.022f,.82f),markerMat);
            marker=mark.GetComponent<Renderer>();
            Root.position=Position;
        }

        public void Apply(MoveDef guard,Vector3 caster,bool selected,int tick,int lastHit)
        {
            Root.position=Position;marker.enabled=selected;
            Vector3 toward=caster-Position;toward.y=0;
            Quaternion q=toward.sqrMagnitude>1e-5f?Quaternion.LookRotation(toward):Quaternion.identity;
            float flinch=LabMath.Fade(tick-lastHit,17f);
            if(Humanoid!=null)
            {
                // Visual-only recoil. The simulation capsule remains anchored at Position.
                Humanoid.Apply(PoseSolver.Sample(guard,0),new CastAnchor(Position,q*Quaternion.Euler(-12f*flinch,4f*flinch,0)));
            }
            else
            {
                body.localRotation=q*Quaternion.Euler(-11f*flinch,0,2f*flinch);
            }
        }

        public bool Intersects(Vector3 a,Vector3 b)
        {
            Vector3 top=Position+Vector3.up*Top,bottom=Position+Vector3.up*Bottom;
            float combined=Radius+.075f;
            return LabMath.SegmentDistance(a,b,bottom,top)<=combined*combined;
        }
    }

    internal sealed class ArenaStage
    {
        public readonly Transform Root;
        public readonly PuppetRig Caster;
        public readonly TargetSlot[] Targets;
        public readonly Camera Camera;
        readonly List<Material> materials=new List<Material>();
        Mesh gridMesh;
        readonly Light key;
        public ArenaStage(Transform parent,MoveDef guard)
        {
            Root=new GameObject("Training hall / generated runtime").transform;Root.SetParent(parent,false);
            Material stone=Lit("Dark stone",ArenaPalette.Stone),floor=Lit("Arena slate",ArenaPalette.Floor),
                grid=Lit("Scale guide",ArenaPalette.Grid),wood=Lit("Warm timber",ArenaPalette.Wood),
                straw=Lit("Straw",ArenaPalette.Straw),trim=Lit("Brass trim",ArenaPalette.Accent,.22f),
                puppet=Lit("Caster porcelain",ArenaPalette.Puppet),joints=Lit("Puppet joint",ArenaPalette.Joint),
                target=Lit("Opposing target",ArenaPalette.Target),bodyMarker=Lit("Target selection",ArenaPalette.Accent);
            BuildCourtyard(stone,floor,grid,wood,trim);
            Caster=new PuppetRig("Caster - unarmed",Root,puppet,joints,trim);
            Targets=new[]{
                new TargetSlot("Mannequin",0,new Vector3(0,0,1.12f),Root,target,joints,trim,straw,wood,bodyMarker,guard),
                new TargetSlot("Straw dummy A",1,new Vector3(4.3f,0,2.9f),Root,target,joints,trim,straw,wood,bodyMarker,guard),
                new TargetSlot("Training post",2,new Vector3(-4.4f,0,2.8f),Root,target,joints,trim,straw,wood,bodyMarker,guard),
                new TargetSlot("Straw dummy B",1,new Vector3(0,0,7.2f),Root,target,joints,trim,straw,wood,bodyMarker,guard)
            };
            var camObj=new GameObject("Review camera");camObj.transform.SetParent(Root,false);camObj.tag="MainCamera";
            Camera=camObj.AddComponent<Camera>();Camera.clearFlags=CameraClearFlags.SolidColor;
            Camera.backgroundColor=ArenaPalette.Sky;Camera.nearClipPlane=.07f;Camera.farClipPlane=90f;
            Camera.allowHDR=true;Camera.allowMSAA=true;
            var sun=new GameObject("Warm diagonal key");sun.transform.SetParent(Root,false);
            key=sun.AddComponent<Light>();key.type=LightType.Directional;key.color=ArenaPalette.LightWarm;
            key.intensity=1.18f;key.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(46f,-32f,0f);
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=ArenaPalette.CoolAmbient;
            RenderSettings.ambientEquatorColor=ArenaPalette.Grid;RenderSettings.ambientGroundColor=ArenaPalette.GroundAmbient;
            RenderSettings.skybox=null;
            RenderSettings.fog=true;RenderSettings.fogColor=ArenaPalette.Sky;
            RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=26f;RenderSettings.fogEndDistance=62f;
        }

        Material Lit(string name,Color color,float metal=0f)
        {
            bool urp=GraphicsSettings.currentRenderPipeline!=null;
            Shader s=Shader.Find(urp?"Universal Render Pipeline/Lit":"Standard");
            if(s==null)s=Shader.Find("Unlit/Color");
            if(s==null)throw new System.InvalidOperationException("No usable stage shader");
            Material template=urp?Resources.Load<Material>("TuTien/StageUrpTemplate"):null;
            var m=template!=null?new Material(template):new Material(s);m.name=name;
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            else if(m.HasProperty("_Color"))m.SetColor("_Color",color);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.20f);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.20f);
            materials.Add(m);return m;
        }

        public static GameObject Shape(string name,PrimitiveType primitive,Transform parent,Vector3 p,Vector3 scale,Material material)
        {
            var o=GameObject.CreatePrimitive(primitive);o.name=name;o.transform.SetParent(parent,false);
            o.transform.localPosition=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;
            var c=o.GetComponent<Collider>();if(c!=null)c.enabled=false;
            return o;
        }

        void BuildCourtyard(Material stone,Material floor,Material grid,Material wood,Material trim)
        {
            Shape("Foundation",PrimitiveType.Cube,Root,new Vector3(0,-.29f,0),new Vector3(25f,.42f,26f),stone);
            Shape("Practice floor",PrimitiveType.Cube,Root,new Vector3(0,-.10f,0),new Vector3(20f,.19f,22f),floor);
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-10.3f:10.3f,z=i<2?-10.8f:10.8f;
                Shape("Gate footing",PrimitiveType.Cube,Root,new Vector3(x,.22f,z),new Vector3(1.4f,.44f,1.4f),stone);
                Shape("Gate column",PrimitiveType.Cube,Root,new Vector3(x,1.9f,z),new Vector3(.67f,3.4f,.67f),wood);
                Shape("Gate shoulder",PrimitiveType.Cube,Root,new Vector3(x,3.66f,z),new Vector3(.99f,.24f,.99f),trim);
                Shape("Gate cap",PrimitiveType.Cube,Root,new Vector3(x,3.88f,z),new Vector3(1.24f,.2f,1.24f),stone);
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?-10.3f:10.3f;
                Shape("Boundary ledge",PrimitiveType.Cube,Root,new Vector3(x,.15f,0),new Vector3(.55f,.30f,21.8f),stone);
                Shape("Ledge bronze edge",PrimitiveType.Cube,Root,new Vector3(x,.31f,0),new Vector3(.61f,.06f,21.8f),wood);
            }
            Shape("Rear practice wall",PrimitiveType.Cube,Root,new Vector3(0,1.10f,10.8f),new Vector3(18.2f,2.20f,.42f),stone);
            Shape("Rear beam",PrimitiveType.Cube,Root,new Vector3(0,2.27f,10.8f),new Vector3(18.5f,.24f,.65f),wood);
            for(int k=-2;k<=2;k++)
            {
                Shape("Wall inset",PrimitiveType.Cube,Root,new Vector3(k*3.3f,1.12f,10.55f),new Vector3(2.6f,1.27f,.08f),grid);
                Shape("Wall seam",PrimitiveType.Cube,Root,new Vector3(k*3.3f-.95f,1.12f,10.45f),new Vector3(.075f,1.32f,.10f),trim);
            }
            // Static metre-scale grid in one draw; no extra Renderer for each line.
            var v=new List<Vector3>();var n=new List<Vector3>();var ind=new List<int>();
            for(int k=-9;k<=9;k++)
            {
                float w=k%5==0?.025f:.008f;
                GridQuad(v,n,ind,k-w,-10f,k+w,10f);
                GridQuad(v,n,ind,-9.5f,k-w,9.5f,k+w);
            }
            gridMesh=new Mesh{name="Training grid"};gridMesh.SetVertices(v);gridMesh.SetNormals(n);gridMesh.SetTriangles(ind,0);
            var o=new GameObject("Meter grid");o.transform.SetParent(Root,false);
            o.AddComponent<MeshFilter>().sharedMesh=gridMesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=grid;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
        static void GridQuad(List<Vector3> v,List<Vector3> n,List<int> idx,float x0,float z0,float x1,float z1)
        {
            int a=v.Count;const float y=.006f;
            v.Add(new Vector3(x0,y,z0));v.Add(new Vector3(x0,y,z1));v.Add(new Vector3(x1,y,z0));v.Add(new Vector3(x1,y,z1));
            for(int i=0;i<4;i++)n.Add(Vector3.up);
            idx.Add(a);idx.Add(a+1);idx.Add(a+2);idx.Add(a+2);idx.Add(a+1);idx.Add(a+3);
        }

        public void Frame(CastAnchor anchor,LabView mode,bool clean)
        {
            Vector3 pivot=anchor.Point(new Vector3(0,1.02f,.70f));
            Vector3 offset;
            switch(mode)
            {
                case LabView.Side:offset=new Vector3(4.4f,1.6f,.2f);break;
                case LabView.High:offset=new Vector3(3.7f,7.5f,-3.7f);break;
                case LabView.Reverse:offset=new Vector3(-3.8f,1.7f,3.4f);break;
                case LabView.Wide:offset=new Vector3(8.5f,7.8f,-9.2f);break;
                default:offset=new Vector3(2.4f,2.2f,-4.5f);break;
            }
            Camera.transform.position=pivot+anchor.Dir(offset);
            Camera.transform.LookAt(pivot);
            Camera.fieldOfView=mode==LabView.Wide?54f:mode==LabView.High?48f:43f;
            // A clean take uses the full viewport; keep this mode fixed for the comparison session.
            Camera.rect=clean?new Rect(0,0,1,1):new Rect(.235f,.115f,.765f,.885f);
        }

        public void Dispose()
        {
            if(gridMesh!=null)Object.Destroy(gridMesh);
            foreach(var m in materials)if(m!=null)Object.Destroy(m);
            if(Root!=null)Object.Destroy(Root.gameObject);
        }
    }
}
