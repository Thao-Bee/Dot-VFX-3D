using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TuTienLab
{
    [DisallowMultipleComponent]
    public sealed class MartialArena : MonoBehaviour
    {
        public MartialCatalog Catalog{get;private set;}
        public Sequence Selected=>sequences[selection];
        public int SequenceIndex=>selection;
        public int TargetIndex{get;private set;}
        public string TargetName=>stage==null?"—":stage.Targets[TargetIndex].Name;
        public int TargetCount=>stage?.Targets.Length??0;
        public int Tick{get;private set;}
        public int Seed{get;private set;}=31415;
        public int TotalDamage{get;private set;}
        public int Hits{get;private set;}
        public int Misses{get;private set;}
        public int EventCount=>eventCount;
        public FxQuality Quality{get;private set;}=FxQuality.High;
        public LabView View{get;private set;}=LabView.Shoulder;
        public float Speed{get;private set;}=1f;
        public bool Ready{get;private set;}
        public bool Playing{get;private set;}
        public bool HasCast{get;private set;}
        public bool Clean{get;private set;}
        public bool ShowDamage{get;private set;}=true;
        public int LayerMask{get;private set;}=7;
        public string Status{get;private set;}="Loading source...";
        public bool Capturing{get;private set;}
        public int CoreVertices=>fx?.CoreVertices??0;
        public int DustVertices=>fx?.DustVertices??0;
        public int CoreDropped=>fx?.CoreDropped??0;
        public int DustDropped=>fx?.DustDropped??0;
        public Camera LabCamera=>stage?.Camera;

        readonly List<Sequence> sequences=new List<Sequence>();
        ArenaStage stage;
        MartialFx fx;
        ArenaHud hud;
        int selection,eventCount;
        bool cancelCapture;
        HitInfo[] events;
        int[] lastHit;
        Vector3 basePosition;
        Quaternion facing=Quaternion.identity;
        CastAnchor anchor;
        double accumulation;
        bool dirty=true;

        void Awake()
        {
            try
            {
                Catalog=MartialCatalog.Read(Resources.Load<TextAsset>("TuTien/MartialCatalog"));
                foreach(var m in Catalog.moves)sequences.Add(Sequence.Single(m));
                foreach(var c in Catalog.combos)sequences.Add(Sequence.From(Catalog,c));
                Shader shader=Resources.Load<Shader>("TuTien/MortalFx");
                if(shader==null)shader=Shader.Find("TuTien/Mortal Motion");
                Texture2D dust=Resources.Load<Texture2D>("TuTien/DustMaskAtlas");
                if(shader==null||!shader.isSupported||dust==null)throw new InvalidOperationException("Missing/unsupported MortalFx shader or DustMaskAtlas.");
                stage=new ArenaStage(transform,Catalog.moves[0]);
                fx=new MartialFx(stage.Root,shader,dust);
                events=new HitInfo[8*stage.Targets.Length];lastHit=new int[stage.Targets.Length];
                anchor=new CastAnchor(basePosition,facing);
                hud=new ArenaHud(this,transform);
                Ready=true;
                ResetPreview();
                Status="READY | 60 simulation ticks/s | no weapons";
                RenderFrame();
            }
            catch(Exception e){Status="Setup failed: "+e.Message;Debug.LogError("[TuTien Lab] "+Status,this);}
        }

        public HitInfo EventAt(int index)=>events[index];
        public int SequenceCount=>sequences.Count;
        public string SequenceId(int i)=>sequences[i].Id;
        public int Duration=>Ready?Selected.Duration:1;
        public int ActiveMoveIndex=>Ready?Selected.ActiveIndex(Tick):0;
        public string MoveLabel=>Ready?Selected.Moves[ActiveMoveIndex].name:"—";

        void Update()
        {
            if(!Ready)return;
            if(Capturing){
#if ENABLE_INPUT_SYSTEM
                if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)cancelCapture=true;
#elif ENABLE_LEGACY_INPUT_MANAGER
                if(Input.GetKeyDown(KeyCode.Escape))cancelCapture=true;
#endif
                return;
            }
            ReadInput();
            if(!Playing)return;
            accumulation+=Time.unscaledDeltaTime*Speed*MartialCatalog.TickRate;
            int steps=(int)accumulation;
            if(steps<=0)return;
            accumulation-=steps;Tick=Mathf.Min(Duration,Tick+steps);dirty=true;
            if(Tick>=Duration){Playing=false;accumulation=0;}
        }

        void LateUpdate()
        {
            if(!Ready)return;
            if(dirty)RenderFrame();
            hud.Refresh();
        }

        void ReadInput()
        {
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;if(k==null)return;
            Vector2 walk=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            if(k.spaceKey.wasPressedThisFrame)PlayPause();
            if(k.rKey.wasPressedThisFrame)ResetPreview();
            if(k.rightArrowKey.wasPressedThisFrame)Step(1);
            if(k.leftArrowKey.wasPressedThisFrame)Step(-1);
            if(k.qKey.wasPressedThisFrame)Select(-1);
            if(k.eKey.wasPressedThisFrame)Select(1);
            if(k.tabKey.wasPressedThisFrame)SelectTarget(1);
            if(k.zKey.wasPressedThisFrame)SnapTarget();
            if(k.cKey.wasPressedThisFrame)NextView();
            if(k.hKey.wasPressedThisFrame)ToggleClean();
            if(k.fKey.wasPressedThisFrame)NextLayer();
#elif ENABLE_LEGACY_INPUT_MANAGER
            Vector2 walk=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            if(Input.GetKeyDown(KeyCode.Space))PlayPause();
            if(Input.GetKeyDown(KeyCode.R))ResetPreview();
            if(Input.GetKeyDown(KeyCode.RightArrow))Step(1);
            if(Input.GetKeyDown(KeyCode.LeftArrow))Step(-1);
            if(Input.GetKeyDown(KeyCode.Q))Select(-1);
            if(Input.GetKeyDown(KeyCode.E))Select(1);
            if(Input.GetKeyDown(KeyCode.Tab))SelectTarget(1);
            if(Input.GetKeyDown(KeyCode.Z))SnapTarget();
            if(Input.GetKeyDown(KeyCode.C))NextView();
            if(Input.GetKeyDown(KeyCode.H))ToggleClean();
            if(Input.GetKeyDown(KeyCode.F))NextLayer();
#else
            Vector2 walk=Vector2.zero;
#endif
            if(!HasCast && walk.sqrMagnitude>0.01f)
            {
                Vector3 d=new Vector3(walk.x,0,walk.y).normalized*2.2f*Time.unscaledDeltaTime;
                basePosition+=facing*d;basePosition.x=Mathf.Clamp(basePosition.x,-8.5f,8.5f);
                basePosition.z=Mathf.Clamp(basePosition.z,-9f,9f);FaceTarget();
                anchor=new CastAnchor(basePosition,facing);dirty=true;
            }
        }

        void FaceTarget()
        {
            Vector3 delta=stage.Targets[TargetIndex].Position-basePosition;delta.y=0f;
            if(delta.sqrMagnitude>.001f)facing=Quaternion.LookRotation(delta,Vector3.up);
        }

        public void ResetPreview()
        {
            if(!Ready)return;
            Tick=0;HasCast=false;Playing=false;accumulation=0;eventCount=0;
            anchor=new CastAnchor(basePosition,facing);dirty=true;Status="Ready — choose a move and cast.";
        }
        public void Select(int delta)
        {
            selection=(selection+delta+sequences.Count)%sequences.Count;ResetPreview();
        }
        public void SelectCombos(bool combos)
        {selection=combos?Catalog.moves.Length:0;ResetPreview();}
        public void SelectTarget(int delta)
        {
            TargetIndex=(TargetIndex+delta+stage.Targets.Length)%stage.Targets.Length;
            FaceTarget();ResetPreview();
        }
        public void NudgeTarget(float x,float z)
        {
            var slot=stage.Targets[TargetIndex];
            Vector3 p=slot.Position+facing*new Vector3(x,0,z);
            slot.Position=new Vector3(Mathf.Clamp(p.x,-9f,9f),0f,Mathf.Clamp(p.z,-9f,9f));
            // Preserve attack heading while shifting the target to make deliberate hit/miss comparisons.
            ResetPreview();
        }
        public void Recenter()
        {
            basePosition=Vector3.zero;
            stage.Targets[TargetIndex].Position=new Vector3(0,0,1.12f);
            facing=Quaternion.identity;ResetPreview();
        }

        public void SnapTarget()
        {
            // Study-only setup: choose an idle target point matching as many authored contact tips as possible.
            // Never moves a target or the caster during a cast; lock heading before generating candidate points.
            ResetPreview();
            var candidates=new List<Vector3>();var avg=Vector3.zero;
            foreach(var m in Selected.Moves)
            {
                var p=PoseSolver.Sample(m,m.impactTick);
                Vector3 point=anchor.Point(p.Contact(m.effector));point.y=0;
                candidates.Add(point);avg+=point;
            }
            candidates.Add(avg/Selected.Moves.Length);
            var slot=stage.Targets[TargetIndex];Vector3 best=slot.Position;int max=-1;
            foreach(Vector3 p in candidates)
            {
                slot.Position=p;
                int count=0;
                foreach(var m in Selected.Moves)
                {
                    if(Touch(m,slot,anchor,out _,out _))count++;
                }
                if(count>max){max=count;best=p;}
            }
            slot.Position=best;
            dirty=true;Status=$"Contact setup: {max}/{Selected.Moves.Length} beats at fixed target.";
        }

        void StartCast()
        {
            anchor=new CastAnchor(basePosition,facing);Tick=0;HasCast=true;accumulation=0;
            CalculateEvents();dirty=true;Status="Cast locked | seed "+Seed;
        }
        public void PlayPause()
        {
            if(!Ready||Capturing)return;
            if(Playing){Playing=false;return;}
            if(!HasCast||Tick>=Duration)StartCast();
            Playing=true;
        }
        public void Seek(int tick)
        {
            if(!Ready||Capturing)return;
            if(!HasCast)StartCast();
            Playing=false;accumulation=0;Tick=Mathf.Clamp(tick,0,Duration);dirty=true;
        }
        public void Step(int delta)=>Seek(Tick+delta);
        public void NextSeed(){Seed=unchecked(Seed+7919);ResetPreview();}
        public void NextSpeed(){Speed=Speed==.25f?.5f:Speed==.5f?1f:Speed==1f?2f:.25f;}
        public void NextQuality(){Quality=(FxQuality)(((int)Quality+1)%3);dirty=true;}
        public void NextView(){View=(LabView)(((int)View+1)%5);dirty=true;}
        public void ToggleClean(){Clean=!Clean;dirty=true;}
        public void ToggleDamage(){ShowDamage=!ShowDamage;dirty=true;}
        public void NextLayer(){LayerMask=LayerMask==7?1:LayerMask==1?2:LayerMask==2?4:LayerMask==4?0:7;dirty=true;}

        static bool Touch(MoveDef m,TargetSlot slot,CastAnchor a,out Vector3 tip,out Vector3 direction)
        {
            RigPose before=PoseSolver.Sample(m,m.impactTick-1),now=PoseSolver.Sample(m,m.impactTick);
            Vector3 p=a.Point(before.Contact(m.effector)),q=a.Point(now.Contact(m.effector));
            tip=q;direction=q-p;
            bool hit=slot.Intersects(p,q);
            if(!hit&&m.effector=="BothHands")
            {
                p=a.Point(before.Contact(m.effector,true));q=a.Point(now.Contact(m.effector,true));
                tip=q;direction=q-p;hit=slot.Intersects(p,q);
            }
            if(direction.sqrMagnitude<1e-5f)direction=a.Dir(Vector3.forward);
            return hit;
        }

        void CalculateEvents()
        {
            eventCount=0;
            for(int i=0;i<Selected.Moves.Length;i++)
            {
                var move=Selected.Moves[i];int tick=Selected.Starts[i]+move.impactTick;
                for(int target=0;target<stage.Targets.Length;target++)
                {
                    bool hit=Touch(move,stage.Targets[target],anchor,out Vector3 point,out Vector3 direction);
                    events[eventCount++]=new HitInfo(tick,i,target,hit?LabMath.Damage(Seed,i,target):0,point,direction,hit);
                }
            }
        }

        void RenderFrame()
        {
            dirty=false;TotalDamage=Hits=Misses=0;
            for(int i=0;i<lastHit.Length;i++)lastHit[i]=-1000;
            for(int i=0;i<eventCount;i++)
            {
                var h=events[i];if(h.Tick>Tick)continue;
                if(h.Hit){Hits++;TotalDamage+=h.Damage;lastHit[h.TargetIndex]=h.Tick;}
                else if(h.TargetIndex==TargetIndex)Misses++;
            }
            MoveDef m=Selected.Moves[Selected.ActiveIndex(Tick)];
            int local=HasCast?Tick-Selected.Starts[Selected.ActiveIndex(Tick)]:0;
            stage.Caster.Apply(PoseSolver.Sample(m,local),anchor);
            for(int i=0;i<stage.Targets.Length;i++)
                stage.Targets[i].Apply(Catalog.moves[0],anchor.Origin,i==TargetIndex,Tick,lastHit[i]);
            stage.Frame(anchor,View,Clean);
            fx.Sample(Selected,Tick,Seed,anchor,events,eventCount,stage.Camera,Quality,HasCast,LayerMask);
            if(CoreDropped>0)Status="FAIL: core geometry budget overflow";
        }

        public void Capture()
        {
            if(Ready&&!Capturing)StartCoroutine(CaptureRoutine());
        }
        IEnumerator CaptureRoutine()
        {
            if(!HasCast)StartCast();
            Capturing=true;Playing=false;cancelCapture=false;
            int oldTick=Tick;bool oldClean=Clean;
            const int cap=240;
            // Export a bounded sequence only on explicit button press, not background monitoring.
            int first=Mathf.Clamp(Tick-24,0,Mathf.Max(0,Duration-(cap-1)));
            int count=Mathf.Min(cap,Duration-first+1);
            string root=Application.isEditor?Path.GetFullPath(Path.Combine(Application.dataPath,"..","Captures")):Path.Combine(Application.persistentDataPath,"Captures");
            string folder=Path.Combine(root,Selected.Id+"_"+Seed+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"));
            string failure=null;
            try{Directory.CreateDirectory(folder);}
            catch(Exception e){failure=e.Message;}
            if(failure!=null){Status="Capture blocked: "+failure;Capturing=false;yield break;}
            Clean=true;int saved=0;
            for(int i=0;i<count;i++)
            {
                if(cancelCapture){failure="Cancelled by reviewer";break;}
                Tick=first+i;RenderFrame();hud.Refresh();
                Status=$"Capturing {i+1}/{count} textures";
                yield return null;yield return new WaitForEndOfFrame();
                Texture2D texture=null;
                try
                {
                    texture=ScreenCapture.CaptureScreenshotAsTexture();
                    if(texture==null)throw new IOException("Game view capture unavailable");
                    string path=Path.Combine(folder,$"tick_{Tick:D4}.png");
                    using(var stream=new FileStream(path,FileMode.CreateNew)) {byte[] bytes=texture.EncodeToPNG();stream.Write(bytes,0,bytes.Length);}
                    saved++;
                }
                catch(Exception e){failure=e.Message;}
                finally{if(texture!=null)Destroy(texture);}
                if(failure!=null)break;
            }
            try
            {
                var note=new CaptureNote{sequence=Selected.Id,seed=Seed,view=View.ToString(),firstTick=first,frameCount=saved,
                    tickRate=60,width=Screen.width,height=Screen.height,quality=Quality.ToString(),layerMask=LayerMask,
                    unity=Application.unityVersion,status=failure??"captured"};
                using(var f=new StreamWriter(new FileStream(Path.Combine(folder,"take.json"),FileMode.CreateNew)))f.Write(JsonUtility.ToJson(note,true));
            }
            catch(Exception e){if(failure==null)failure=e.Message;}
            Tick=oldTick;Clean=oldClean;Capturing=false;dirty=true;
            Status=failure==null?$"Saved {saved} native game frames: {Path.GetFileName(folder)}":$"Capture stopped after {saved}: {failure}";
        }

        [Serializable] sealed class CaptureNote
        {
            public string sequence,view,quality,unity,status;
            public int seed,firstTick,frameCount,tickRate,width,height,layerMask;
        }

        void OnDestroy(){hud?.Dispose();fx?.Dispose();stage?.Dispose();}
    }
}
