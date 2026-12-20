using System;
using Game.AI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // One instance per street screen. Only unscaled presentation time passes while open.
    internal sealed class CityEncounterBanner : MonoBehaviour
    {
        internal const float BossSeconds=.85f, LiftSeconds=1.16f;
        internal bool Showing => root!=null;
        internal Canvas ActiveCanvas=>root!=null?root.GetComponent<Canvas>():null;
        internal int BossCards {get; private set;}
        internal bool IsLift {get; private set;}
        private GameObject root;
        private RectTransform ribbon,doorL,doorR,shaft;
        private CanvasGroup ink;
        private Text floor;
        private float clock,duration,resumeScale;
        private Action onFinish;
        private static readonly Color32[] bands={new(46,81,104,255),new(43,106,119,255),new(98,74,63,255),new(54,91,69,255)};
        private static readonly Color32[] accents={new(255,195,90,255),new(158,240,243,255),new(255,152,84,255),new(191,239,99,255)};
        private static readonly string[] names={"ПОЛИЦЕЙСКИЙ","ЛЕДЯНОЙ\nМЯСНИК","ГИГАНТ\nНА КРЫШЕ","ИЛОВЫЙ\nЗАТВОРНИК"};
        private static readonly Color32 dark=new(21,27,40,255), lettering=new(255,245,219,255);
        private static RectTransform Rect(string id,Transform parent,Vector2 min,Vector2 max)
        {
            var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        private static Image Paint(string id,Transform parent,float x,float y,float X,float Y,Color color)
        {
            var r=Rect(id,parent,new Vector2(x,y),new Vector2(X,Y));
            var image=r.gameObject.AddComponent<Image>(); image.color=color;image.raycastTarget=false;return image;
        }
        private static Text Label(string id,string caption,Transform parent,float x,float y,float X,float Y,int max,Color col)
        {
            var r=Rect(id,parent,new Vector2(x,y),new Vector2(X,Y));var t=r.gameObject.AddComponent<Text>();
            t.font=UiFont.Default;t.fontStyle=FontStyle.Bold;t.text=caption;t.color=col;t.alignment=TextAnchor.MiddleLeft;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=8;t.resizeTextMaxSize=max;t.raycastTarget=false;
            t.lineSpacing=.89f;return t;
        }
        internal bool Begin(int district,bool lift,Action finish)
        {
            if(Showing)return false;
            root=new GameObject(lift?"CITY Lift ascent":"CITY Boss announcement",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            var cv=root.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=300;
            var sc=root.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution=new Vector2(960,540);sc.matchWidthOrHeight=.55f;
            // Raycast shield also supports click/tap to skip. Underlying HUD never receives the tap.
            var shield=Paint("Skip",root.transform,0,0,1,1,new Color(0,0,0,lift?.68f:.2f));
            shield.raycastTarget=true;var skip=shield.gameObject.AddComponent<Button>();skip.transition=Selectable.Transition.None;
            skip.onClick.AddListener(()=>{if(clock>.10f) End(true);});
            IsLift=lift;clock=0;duration=lift?LiftSeconds:BossSeconds;
            if(lift) DrawLift();else{DrawBoss(district);BossCards++;}
            onFinish=finish;resumeScale=Time.timeScale;Time.timeScale=0;Frame();return true;
        }
        private void DrawBoss(int d)
        {
            d=Mathf.Clamp(d,0,3);
            ribbon=Rect("Diagonal announcement",root.transform,new Vector2(-.045f,.32f),new Vector2(1.045f,.68f));
            ribbon.localRotation=Quaternion.Euler(0,0,4f);
            ink=ribbon.gameObject.AddComponent<CanvasGroup>();ink.blocksRaycasts=false;
            Paint("Shadow",ribbon,0,-.045f,1,1.04f,dark);
            var band=Paint("District enamel",ribbon,0,0,1,1,bands[d]);
            band.gameObject.AddComponent<RectMask2D>();
            Paint("Upper keyline",band.transform,0,.96f,1,.985f,accents[d]);
            Paint("Lower keyline",band.transform,0,.015f,1,.035f,accents[d]);
            for(int i=0;i<6;i++) Paint("Speed mark",band.transform,.60f+i*.054f,.13f,.64f+i*.054f,.17f,accents[d]);
            Label("District","CITY  /  "+(d+1).ToString("00")+"    •    БОСС",band.transform,.105f,.70f,.56f,.90f,26,accents[d]);
            Label("Boss name",names[d],band.transform,.103f,.09f,.576f,.70f,70,lettering);
            var face=Paint("Portrait",band.transform,.58f,-.41f,.93f,1.18f,Color.white);
            face.sprite=HeavyFrames.Body(d,1,0,0,false,false);face.preserveAspect=true;
            var rim=face.gameObject.AddComponent<Outline>();rim.effectColor=accents[d];rim.effectDistance=new Vector2(2,-2);
        }
        private void DrawLift()
        {
            var well=Paint("Lift cabin",root.transform,.11f,.12f,.89f,.88f,dark);
            well.gameObject.AddComponent<RectMask2D>();
            shaft=Rect("Passing lights",well.transform,Vector2.zero,Vector2.one);
            for(int i=-2;i<5;i++){
                float h=.40f*i;Paint("Landing",shaft,-.02f,h,1.02f,h+.035f,bands[0]);
                Paint("Shaft lamp",shaft,.65f,h+.045f,.79f,h+.07f,accents[0]);
            }
            doorL=Paint("Left door",well.transform,0,0,.49f,1,bands[0]).rectTransform;
            doorR=Paint("Right door",well.transform,.51f,0,1,1,bands[0]).rectTransform;
            Paint("Edge",doorL,.94f,0,.98f,1,accents[0]);Paint("Edge",doorR,.02f,0,.06f,1,accents[0]);
            var header=Paint("Indicator",root.transform,.19f,.71f,.81f,.81f,dark);
            floor=Label("Floor","",header.transform,.04f,0,.97f,1,39,accents[0]);
        }
        private void Frame()
        {
            float t=clock/duration;
            if(IsLift){
                float open=1f-Mathf.SmoothStep(0,1,t/.20f)+Mathf.SmoothStep(0,1,(t-.67f)/.33f);
                float span=((RectTransform)doorL.parent).rect.width*.47f;
                doorL.anchoredPosition=Vector2.left*(span*open);doorR.anchoredPosition=Vector2.right*(span*open);
                shaft.anchoredPosition=Vector2.down*(t*.8f*((RectTransform)shaft.parent).rect.height);
                floor.text=t<.30f?"▲   ЛИФТ   /   03":t<.62f?"▲   ПОДЪЁМ   /   04":"▲   ВЫХОД НА КРЫШУ";
            }else{
                float w=((RectTransform)root.transform).rect.width;
                float enter=Mathf.SmoothStep(0,1,clock/.10f),exit=Mathf.SmoothStep(0,1,(clock-.70f)/.15f);
                ribbon.anchoredPosition=new Vector2((-1+enter+exit)*w,0);ink.alpha=enter*(1-exit);
            }
        }
        private void Update()
        {
            if(!Showing)return;clock+=Time.unscaledDeltaTime;
            var kb=UnityEngine.InputSystem.Keyboard.current;
            if(clock>=duration || clock>.12f && kb!=null && (kb.spaceKey.wasPressedThisFrame||kb.escapeKey.wasPressedThisFrame)){End(true);return;}Frame();
        }
        internal void End(bool complete)
        {
            if(!Showing)return;var done=onFinish;onFinish=null;var panel=root;root=null;
            panel.SetActive(false);Destroy(panel);Time.timeScale=resumeScale;
            if(complete)done?.Invoke();
        }
        private void OnDisable()=>End(false);
    }
}
