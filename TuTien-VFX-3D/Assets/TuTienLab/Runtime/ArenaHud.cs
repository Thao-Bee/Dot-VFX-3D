using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace TuTienLab
{
    internal sealed class ArenaHud
    {
        readonly MartialArena arena;
        readonly GameObject root,side,bottom,eventObject;
        readonly Canvas canvas;
        readonly RectTransform canvasRect;
        readonly Font font;
        readonly Text title,subtitle,target,metrics,clock,status,speed,quality,view,layer,seed,damage;
        readonly Slider timeline;
        readonly Button play,export;
        readonly Text[] popups=new Text[32];
        readonly int[] shownValues=new int[32];

        public ArenaHud(MartialArena arena,Transform parent)
        {
            this.arena=arena;
            root=new GameObject("Training HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(parent,false);canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=10;canvasRect=root.GetComponent<RectTransform>();
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(font==null)throw new InvalidOperationException("Built-in preview font missing.");
            if(UnityEngine.Object.FindFirstObjectByType<EventSystem>()==null)
            {
                eventObject=new GameObject("Lab input",typeof(EventSystem));eventObject.transform.SetParent(parent,false);
#if ENABLE_INPUT_SYSTEM
                var module=eventObject.AddComponent<InputSystemUIInputModule>();module.AssignDefaultActions();
#else
                eventObject.AddComponent<StandaloneInputModule>();
#endif
            }
            side=Box("Control rail",canvasRect,new Vector2(0,0),new Vector2(.235f,1),Vector2.zero,Vector2.zero,ArenaPalette.Panel);
            var rail=side.GetComponent<RectTransform>();
            var layout=side.AddComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(14,14,12,12);
            layout.spacing=5;layout.childControlWidth=true;layout.childForceExpandWidth=true;
            layout.childControlHeight=true;layout.childForceExpandHeight=false;
            AddLabel("TU TIEN / MORTAL",rail,26,FontStyle.Bold,ArenaPalette.Accent,36);
            AddLabel("TRAINING HALL    •    VFX 002",rail,13,FontStyle.Normal,ArenaPalette.Muted,23);
            AddLabel("MOVE LIBRARY · 20 / COMBOS · 8",rail,13,FontStyle.Bold,ArenaPalette.Muted,24);
            var row=Row(rail,36);ButtonIn(row,"SINGLES",()=>arena.SelectCombos(false));ButtonIn(row,"COMBOS",()=>arena.SelectCombos(true));
            title=AddLabel("—",rail,21,FontStyle.Bold,ArenaPalette.White,31);
            subtitle=AddLabel("—",rail,14,FontStyle.Normal,ArenaPalette.Muted,24);
            row=Row(rail,35);ButtonIn(row,"◀  Q",()=>arena.Select(-1));ButtonIn(row,"E  ▶",()=>arena.Select(1));
            target=AddLabel("TARGET —",rail,14,FontStyle.Bold,ArenaPalette.Accent,24);
            row=Row(rail,35);ButtonIn(row,"TAB TARGET",()=>arena.SelectTarget(1));ButtonIn(row,"Z SNAP HIT",()=>arena.SnapTarget());
            row=Row(rail,33);ButtonIn(row,"← MISS",()=>arena.NudgeTarget(-.6f,0));ButtonIn(row,"MISS →",()=>arena.NudgeTarget(.6f,0));
            row=Row(rail,33);ButtonIn(row,"NEAR",()=>arena.NudgeTarget(0,-.45f));ButtonIn(row,"FAR",()=>arena.NudgeTarget(0,.65f));
            row=Row(rail,32);ButtonIn(row,"RECENTER",()=>arena.Recenter());ButtonIn(row,"RESET  R",()=>arena.ResetPreview());
            metrics=AddLabel("—",rail,17,FontStyle.Bold,ArenaPalette.White,29);
            AddLabel("REVIEW TOOLS",rail,13,FontStyle.Bold,ArenaPalette.Muted,22);
            row=Row(rail,32);var vb=ButtonIn(row,"VIEW",()=>arena.NextView());view=vb.GetComponentInChildren<Text>();
            var qb=ButtonIn(row,"FX QUALITY",()=>arena.NextQuality());quality=qb.GetComponentInChildren<Text>();
            row=Row(rail,32);var lb=ButtonIn(row,"FX LAYERS",()=>arena.NextLayer());layer=lb.GetComponentInChildren<Text>();
            var db=ButtonIn(row,"DAMAGE",()=>arena.ToggleDamage());damage=db.GetComponentInChildren<Text>();
            row=Row(rail,32);ButtonIn(row,"CLEAN  H",()=>arena.ToggleClean());
            var sb=ButtonIn(row,"NEXT SEED",()=>arena.NextSeed());seed=sb.GetComponentInChildren<Text>();
            row=Row(rail,35);export=ButtonIn(row,"EXPORT FRAME TAKE",()=>arena.Capture());
            var note=AddLabel("WASD: idle move  |  H: restore UI\nDamage 100–1000 · seeded",rail,12,FontStyle.Normal,ArenaPalette.Muted,38);
            note.horizontalOverflow=HorizontalWrapMode.Wrap;
            bottom=Box("Timeline deck",canvasRect,new Vector2(.235f,0),new Vector2(1,.115f),Vector2.zero,Vector2.zero,ArenaPalette.Panel);
            var deck=bottom.GetComponent<RectTransform>();
            var controls=Box("Timeline controls",deck,new Vector2(0,.44f),new Vector2(1,1),new Vector2(12,1),new Vector2(-12,-8),ArenaPalette.Alpha(ArenaPalette.Panel,0));
            var horiz=controls.AddComponent<HorizontalLayoutGroup>();horiz.spacing=6;horiz.childControlWidth=true;horiz.childForceExpandWidth=false;
            play=ButtonIn(controls.GetComponent<RectTransform>(),"PLAY",()=>arena.PlayPause(),92,34);
            ButtonIn(controls.GetComponent<RectTransform>(),"−1t",()=>arena.Step(-1),58,34);
            ButtonIn(controls.GetComponent<RectTransform>(),"+1t",()=>arena.Step(1),58,34);
            var sp=ButtonIn(controls.GetComponent<RectTransform>(),"1×",()=>arena.NextSpeed(),65,34);speed=sp.GetComponentInChildren<Text>();
            clock=Label(controls.GetComponent<RectTransform>(),"0/0 ticks",15,FontStyle.Bold,ArenaPalette.White);
            var cl=clock.gameObject.AddComponent<LayoutElement>();cl.preferredWidth=205;
            status=Label(controls.GetComponent<RectTransform>(),"Ready",13,FontStyle.Normal,ArenaPalette.Muted);
            var sl=status.gameObject.AddComponent<LayoutElement>();sl.flexibleWidth=1;status.horizontalOverflow=HorizontalWrapMode.Wrap;
            timeline=SliderOn(deck);timeline.onValueChanged.AddListener(x=>arena.Seek(Mathf.RoundToInt(x)));

            for(int i=0;i<popups.Length;i++)
            {
                var t=Label(canvasRect,"",29,FontStyle.Bold,ArenaPalette.Accent);
                RectTransform tr=t.rectTransform;tr.anchorMin=tr.anchorMax=new Vector2(.5f,.5f);
                tr.sizeDelta=new Vector2(180,55);t.alignment=TextAnchor.MiddleCenter;
                var outline=t.gameObject.AddComponent<Outline>();outline.effectColor=ArenaPalette.Ink;outline.effectDistance=new Vector2(1.8f,-1.8f);
                t.raycastTarget=false;t.gameObject.SetActive(false);popups[i]=t;
            }
        }

        static GameObject Box(string name,RectTransform parent,Vector2 min,Vector2 max,Vector2 offMin,Vector2 offMax,Color color)
        {
            var o=new GameObject(name,typeof(RectTransform),typeof(Image));var rt=o.GetComponent<RectTransform>();rt.SetParent(parent,false);
            rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=offMin;rt.offsetMax=offMax;
            o.GetComponent<Image>().color=color;return o;
        }

        Text Label(RectTransform parent,string s,int size,FontStyle style,Color color)
        {
            var o=new GameObject("Label",typeof(RectTransform),typeof(Text));var rt=o.GetComponent<RectTransform>();rt.SetParent(parent,false);
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            var text=o.GetComponent<Text>();text.font=font;text.fontSize=size;text.fontStyle=style;text.color=color;
            text.alignment=TextAnchor.MiddleLeft;text.text=s;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;return text;
        }

        Text AddLabel(string s,RectTransform p,int size,FontStyle style,Color c,float h)
        {
            var t=Label(p,s,size,style,c);var l=t.gameObject.AddComponent<LayoutElement>();l.preferredHeight=h;l.minHeight=h;return t;
        }

        RectTransform Row(RectTransform p,float height)
        {
            var o=new GameObject("Control row",typeof(RectTransform),typeof(HorizontalLayoutGroup),typeof(LayoutElement));
            var rt=o.GetComponent<RectTransform>();rt.SetParent(p,false);
            var h=o.GetComponent<HorizontalLayoutGroup>();h.spacing=5;h.childControlWidth=true;h.childForceExpandWidth=true;
            var l=o.GetComponent<LayoutElement>();l.preferredHeight=height;l.minHeight=height;return rt;
        }

        Button ButtonIn(RectTransform p,string s,Action action,float width=0,float height=32)
        {
            var o=Box("Button "+s,p,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,ArenaPalette.PanelEdge);
            var b=o.AddComponent<Button>();b.targetGraphic=o.GetComponent<Image>();ColorBlock colors=b.colors;
            colors.normalColor=new Color(.93f,.97f,.97f);colors.highlightedColor=new Color(1f,1f,.87f);
            colors.pressedColor=new Color(.69f,.78f,.74f);colors.disabledColor=new Color(.50f,.55f,.55f);
            b.colors=colors;b.onClick.AddListener(()=>action());
            var l=o.AddComponent<LayoutElement>();l.preferredHeight=height;l.minHeight=height;
            if(width>0){l.preferredWidth=width;l.minWidth=width;}else l.flexibleWidth=1;
            var t=Label(o.GetComponent<RectTransform>(),s,13,FontStyle.Bold,ArenaPalette.White);t.alignment=TextAnchor.MiddleCenter;
            t.rectTransform.offsetMin=new Vector2(2,1);t.rectTransform.offsetMax=new Vector2(-2,-1);
            return b;
        }
        Slider SliderOn(RectTransform p)
        {
            var o=Box("Scrubber",p,new Vector2(0,0),new Vector2(1,.40f),new Vector2(18,15),new Vector2(-18,-8),ArenaPalette.Alpha(ArenaPalette.Panel,0));
            var rt=o.GetComponent<RectTransform>();
            var track=Box("Track",rt,new Vector2(0,.39f),new Vector2(1,.61f),Vector2.zero,Vector2.zero,ArenaPalette.PanelEdge);
            var fillArea=Box("Fill",rt,new Vector2(0,.39f),new Vector2(1,.61f),Vector2.zero,Vector2.zero,ArenaPalette.Alpha(ArenaPalette.Panel,0));
            fillArea.GetComponent<Image>().raycastTarget=false;
            var fill=Box("Fill active",fillArea.GetComponent<RectTransform>(),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,ArenaPalette.Accent);
            fill.GetComponent<Image>().raycastTarget=false;
            var handleArea=Box("Handle area",rt,Vector2.zero,Vector2.one,new Vector2(8,0),new Vector2(-8,0),ArenaPalette.Alpha(ArenaPalette.Panel,0));
            handleArea.GetComponent<Image>().raycastTarget=false;
            var handle=Box("Grip",handleArea.GetComponent<RectTransform>(),new Vector2(0,.12f),new Vector2(0,.88f),new Vector2(-7,0),new Vector2(7,0),ArenaPalette.Impact);
            var s=o.AddComponent<Slider>();s.minValue=0;s.maxValue=1;s.wholeNumbers=true;
            s.fillRect=fill.GetComponent<RectTransform>();s.handleRect=handle.GetComponent<RectTransform>();s.targetGraphic=handle.GetComponent<Image>();return s;
        }

        public void Refresh()
        {
            if(!arena.Ready)return;
            bool clean=arena.Clean;side.SetActive(!clean);bottom.SetActive(!clean);
            if(!clean)
            {
                title.text=arena.Selected.Id+" / "+arena.Selected.Name;
                subtitle.text=(arena.Selected.Moves.Length==1?"SINGLE":"COMBO "+arena.Selected.Moves.Length+" BEATS")+"  |  "+arena.MoveLabel;
                target.text="TARGET    "+arena.TargetName;
                metrics.text=$"{arena.Hits} HIT   /   {arena.Misses} SEL MISS   /   {arena.TotalDamage} DMG";
                play.GetComponentInChildren<Text>().text=arena.Playing?"PAUSE":"PLAY";
                speed.text=arena.Speed.ToString("0.##")+"×";quality.text="FX "+arena.Quality;view.text=arena.View.ToString().ToUpperInvariant();
                layer.text=arena.LayerMask==7?"ALL":arena.LayerMask==1?"MOTION":arena.LayerMask==2?"CONTACT":arena.LayerMask==4?"DUST":"FX OFF";
                seed.text="SEED "+arena.Seed;damage.text=arena.ShowDamage?"DAMAGE ON":"DAMAGE OFF";
                timeline.maxValue=arena.Duration;timeline.SetValueWithoutNotify(arena.Tick);
                clock.text=$"{arena.Tick:000}/{arena.Duration:000} t  ·  {arena.Tick/60f:0.00}s";
                status.text=arena.Status+$"   V:{arena.CoreVertices+arena.DustVertices} / drop:{arena.CoreDropped+arena.DustDropped}";
                status.color=arena.CoreDropped>0?ArenaPalette.Red:ArenaPalette.Muted;
                export.interactable=!arena.Capturing;
            }
            int used=0;
            if(!clean && arena.ShowDamage)
            {
                for(int i=0;i<arena.EventCount&&used<popups.Length;i++)
                {
                    var e=arena.EventAt(i);int age=arena.Tick-e.Tick;if(!e.Hit||age<0||age>42)continue;
                    var p=popups[used];float u=age/42f;
                    Vector3 world=e.Contact+Vector3.up*(.35f+u*.66f);
                    Vector3 screen=arena.LabCamera.WorldToScreenPoint(world);
                    if(screen.z<=0)continue;
                    if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,screen,null,out Vector2 local))continue;
                    p.gameObject.SetActive(true);p.rectTransform.anchoredPosition=local+Vector2.right*(i%3-1)*17f;
                    p.color=ArenaPalette.Alpha(ArenaPalette.Accent,LabMath.Fade(age,43f));p.rectTransform.localScale=Vector3.one*(1+.34f*LabMath.Fade(age,10f));
                    if(shownValues[used]!=e.Damage){shownValues[used]=e.Damage;p.text=e.Damage.ToString();}
                    used++;
                }
            }
            for(int i=used;i<popups.Length;i++)if(popups[i].gameObject.activeSelf)popups[i].gameObject.SetActive(false);
        }

        public void Dispose(){if(root!=null)UnityEngine.Object.Destroy(root);if(eventObject!=null)UnityEngine.Object.Destroy(eventObject);}
    }
}
