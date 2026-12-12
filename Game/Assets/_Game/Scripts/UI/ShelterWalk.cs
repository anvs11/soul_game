using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Input;
using Game.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class ShelterWalk : MonoBehaviour
    {
        private const float Unit=32;
        private sealed class Station
        {
            public string title;
            public Action activate;
            public Rect bounds;
            public BoxCollider2D collider;
            public RawImage picture;
        }

        private readonly List<Station> stations=new();
        private readonly Dictionary<string,Texture2D> art=new();
        private readonly List<RawImage> progressItems=new();
        private RectTransform world;
        private RawImage player,fire,guest;
        private Text title,summary;
        private Button use;
        private LocalInputSource input;
        private CityShelterRooms rooms;
        private Func<Stage5Runtime> runtime;
        private Func<RectTransform> external;
        private Station nearest;
        private GameObject obstacles;
        private Vector2 position;
        private float cameraX,restUntil,repeatAt;
        private int lastAction;
        private bool dialogOpen;
        private float refreshAt;
        private readonly Texture2D[] flames=new Texture2D[4];
        private RawImage plant;
        private float wateredUntil;
        private Text guide;
        private long revision=-1;
        private string currentRoom;
        private bool held;
        private GameObject touchPad;
        internal Vector2 Position => position;
        internal string CurrentRoom => currentRoom;
        internal string Nearby => nearest?.title;
        internal RectTransform View => (RectTransform)transform;

        internal void Build(CityShelterRooms dialogs,Func<Stage5Runtime> session,Action start,Action profile,
            Func<RectTransform> profilePanel,Text header,Text stats)
        {
            rooms=dialogs; runtime=session; external=profilePanel; title=header; summary=stats;
            View.sizeDelta=new Vector2(1024,520);
            View.anchoredPosition=Vector2.up*8;
            gameObject.AddComponent<RectMask2D>();
            world=new GameObject("Подвал",typeof(RectTransform)).GetComponent<RectTransform>();
            world.SetParent(View,false);
            obstacles=new GameObject("Основания мебели");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obstacles,gameObject.scene);
            obstacles.SetActive(false);
            input=transform.parent.GetComponent<LocalInputSource>();
            Floor(0,-13,2,12,10);
            Floor(1,0,0,20,14);
            Floor(2,21,1,14,12);
            foreach(int x in new[]{-1,20})
            {
                Image("passage",new Vector2(x+.5f,7),1.25f,2);
            }
            Add("exit",8,13,4,1,"Выход в CITY",start,2.4f);
            Add("map",13,10,4,2,"Карта вылазок",rooms.Map);
            Add("sofa",1,10,6,2,"Выживший",()=>rooms.Hero(0));
            Add("terminal",1,8,2,1,"Профиль",profile,1.9f);
            Add("capsule",2,1,2,3);
            Add("vending",17,8,2,3);
            for(int i=0;i<4;i++)
            {
                int seat=i+1;
                Add("seat",6+2*i,1,1.45f,2,"Место героя "+seat,()=>rooms.Hero(seat));
            }
            Add("bed",-12,8,4,3,"Отдохнуть",()=>restUntil=Time.unscaledTime+1.6f);
            Add("shelf",-6,10,4,1,"Трофеи",()=>rooms.Memories("Трофеи"),1.5f,false);
            Add("plant",-12,4,1,1,"Полить цветок",()=>{wateredUntil=Time.unscaledTime+20;rooms.Memories("Цветок");},1.65f);
            Add("album",-9,3,3,2,"Фотоальбом",()=>rooms.Memories("Фотоальбом"));
            Add("forge",26,9,4,3,null,null,4);
            Add("bench",30,4,4,2,"Верстак",rooms.Workshop);
            Add("rack",23,2,5,2,"Стойка снаряжения",()=>rooms.Memories("Снаряжение"));
            Add("shelf",31,11,4,1,null,null,1.45f,false);
            for(int i=0;i<4;i++) flames[i]=Texture("fire",48,48,i);
            fire=Image("fire",new Vector2(28,10.05f),1.5f,1.5f);
            guest=Image("guest",new Vector2(16.6f,3.8f),1,1.5f);
            guest.raycastTarget=true;
            guest.gameObject.AddComponent<Button>().onClick.AddListener(()=>Open(()=>rooms.Hero(0)));
            guide=Stage5PreviewView.Label("Переходы",transform,new Vector2(0,-222),new Vector2(650,46),20);
            guide.color=CityPixels.Tint(0xffda91);
            player=Image("player",Vector2.zero,1,1.5f);
            player.raycastTarget=true;
            player.gameObject.AddComponent<Button>().onClick.AddListener(()=>Open(()=>rooms.Hero(0)));
            use=Stage5PreviewView.Button("Взаимодействие",transform,new Vector2(320,-218),Use);
            use.image.color=CityPixels.Tint(0x245756);
            var pad=Image("pad",Vector2.zero,4,4);
            pad.rectTransform.SetParent(transform,false);
            pad.rectTransform.anchoredPosition=new Vector2(-429,-174);
            pad.color=new Color(1,1,1,.62f);
            var handle=Image("handle",Vector2.zero,2.4f,2.4f);
            handle.rectTransform.SetParent(pad.rectTransform,false);
            handle.color=new Color(1,1,1,.85f);
            handle.raycastTarget=true;
            var stick=handle.gameObject.AddComponent<OnScreenStick>();
            stick.controlPath="<Gamepad>/leftStick";
            stick.movementRange=48;
            touchPad=pad.gameObject;
            touchPad.SetActive(Application.isMobilePlatform || Touchscreen.current!=null);
        }

        private void Floor(int zone,int x,int y,int w,int h)
        {
            var key="floor"+zone;
            art[key]=ShelterArt.Floor(zone,w,h);
            Image(key,new Vector2(x+w*.5f,y+h*.5f+.75f),w+1,h+2.5f);
        }

        private Texture2D Texture(string id,int w,int h,int state)
        {
            string key=id+state;
            if(!art.TryGetValue(key,out var texture)) art[key]=texture=ShelterArt.Item(id,w,h,state);
            return texture;
        }

        private RawImage Image(string id,Vector2 point,float w,float h)
        {
            var img=new GameObject(id,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            img.rectTransform.SetParent(world,false);
            img.rectTransform.sizeDelta=new Vector2(w,h)*Unit;
            img.rectTransform.anchoredPosition=point*Unit;
            img.texture=art.TryGetValue(id,out var floor)?floor:Texture(id,Mathf.RoundToInt(w*Unit),Mathf.RoundToInt(h*Unit),0);
            img.raycastTarget=false;
            if(id=="plant") plant=img;
            if(id is "rack" or "album" or "plant" or "shelf") progressItems.Add(img);
            return img;
        }

        private void Add(string id,float x,float y,float w,float h,string label=null,Action action=null,float height=0,bool solid=true)
        {
            var rect=new Rect(x,y,w,h);
            float visible=Mathf.Max(h,height);
            var view=Image(id,new Vector2(x+w/2,y+visible/2),w,visible);
            var station=new Station{title=label,activate=action,bounds=rect,picture=view};
            stations.Add(station);
            if(solid)
            {
                var box=obstacles.AddComponent<BoxCollider2D>();
                box.offset=rect.center; box.size=rect.size; box.isTrigger=true;
                station.collider=box;
            }
            if(action==null) return;
            view.raycastTarget=true;
            var button=view.gameObject.AddComponent<Button>();
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>Open(action));
        }

        private void OnEnable()
        {
            if(obstacles==null) return;
            obstacles.SetActive(true);
            Physics2D.SyncTransforms();
            position=new Vector2(10,6);
            cameraX=10; restUntil=0; lastAction=Time.frameCount;
            revision=-1;
            RefreshView(0);
        }

        private void OnDisable()
        {
            if(obstacles!=null) obstacles.SetActive(false);
        }

        private void OnDestroy()
        {
            if(obstacles!=null) Destroy(obstacles);
            foreach(var texture in art.Values) Destroy(texture);
        }

        private RectTransform Dialog()
        {
            var other=external();
            return other!=null && other.gameObject.activeInHierarchy ? other : rooms.Active;
        }

        private void Open(Action action)
        {
            if(Dialog()!=null || lastAction==Time.frameCount) return;
            lastAction=Time.frameCount;
            action();
        }

        private void Use()
        {
            if(nearest!=null) Open(nearest.activate);
        }

        internal bool CanStand(Vector2 point)
        {
            const float r=.36f;
            bool inside=point.x>=-13+r && point.x<=35-r && (Mathf.Abs(point.y-7)<=1-r ||
                point.x<=-1-r && Mathf.Abs(point.y-7)<=5-r ||
                point.x>=r && point.x<=20-r && Mathf.Abs(point.y-7)<=7-r ||
                point.x>=21+r && Mathf.Abs(point.y-7)<=6-r);
            if(!inside) return false;
            foreach(var s in stations)
                if(s.collider!=null && (point-s.collider.ClosestPoint(point)).sqrMagnitude<r*r) return false;
            return true;
        }

        private int facing;
        private float walkingUntil;
        internal void Walk(Vector2 delta)
        {
            if(delta.sqrMagnitude>.000001f)
            {
                facing=CityFigure.Face(delta);
                walkingUntil=Time.unscaledTime+.06f;
            }
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.18f));
            var step=delta/steps;
            for(int i=0;i<steps;i++)
            {
                var across=position+Vector2.right*step.x;
                if(CanStand(across)) position=across;
                var along=position+Vector2.up*step.y;
                if(CanStand(along)) position=along;
            }
        }

        private void Update()
        {
            if(!Application.isMobilePlatform)
            {
                if(Touchscreen.current?.primaryTouch.press.isPressed==true) touchPad.SetActive(true);
                else if(Keyboard.current?.anyKey.wasPressedThisFrame==true || Mouse.current?.leftButton.wasPressedThisFrame==true)
                    touchPad.SetActive(false);
            }
            var cmd=input.ReadCommand();
            var dialog=Dialog();
            if(dialog!=null)
            {
                dialogOpen=true;
                if(cmd.PausePressed) {dialog.gameObject.SetActive(false);lastAction=Time.frameCount;}
                else Navigate(dialog,cmd);
                return;
            }
            if(dialogOpen)
            {
                dialogOpen=false;
                revision=-1;
                held=false;
            }
            if(Time.unscaledTime>=restUntil) Walk(cmd.Move*(6*Mathf.Min(Time.unscaledDeltaTime,.1f)));
            RefreshView(Time.unscaledDeltaTime);
            if(cmd.InteractPressed) Use();
            else if(cmd.SwitchPressed) Open(()=>rooms.Hero(0));
        }

        private void Navigate(RectTransform panel,PlayerCommand cmd)
        {
            // The UI module has no navigation in combat. Use the same move/interact actions in menus.
            var system=EventSystem.current;
            if(system==null || lastAction==Time.frameCount) return;
            float axis=Mathf.Abs(cmd.Move.x)>Mathf.Abs(cmd.Move.y)?-cmd.Move.x:cmd.Move.y;
            bool moving=Mathf.Abs(axis)>.55f;
            if(!moving) held=false;
            if(!cmd.InteractPressed && (!moving || held && Time.unscaledTime<repeatAt)) return;
            var buttons=panel.GetComponentsInChildren<Button>().Where(b=>b.IsInteractable()).ToArray();
            if(buttons.Length==0) return;
            int index=Array.FindIndex(buttons,b=>b.gameObject==system.currentSelectedGameObject);
            if(index<0 && cmd.InteractPressed) {system.SetSelectedGameObject(buttons[^1].gameObject);return;}
            if(moving)
            {
                held=true;repeatAt=Time.unscaledTime+.26f;
                index=(Mathf.Max(0,index)+(axis<0?1:-1)+buttons.Length)%buttons.Length;
            }
            var choice=buttons[Mathf.Max(0,index)];
            system.SetSelectedGameObject(choice.gameObject);
            if(cmd.InteractPressed) {lastAction=Time.frameCount; choice.onClick.Invoke();}
        }

        private void RefreshView(float dt)
        {
            string area=position.x<-.5f?"Личная комната":position.x>20.5f?"Мастерская":"Общий зал";
            if(currentRoom!=area || revision<0 || Time.unscaledTime>=refreshAt)
                RefreshKit(area);
            float t=Time.unscaledTime;
            fire.texture=flames[(int)(t*7)%4];

            plant.color=t<wateredUntil ? new Color(.56f,1,.96f) : Color.white;
            int step=t<walkingUntil ? ((int)(t*12)%4) switch {1=>1,3=>-1,_=>0} : 0;
            player.texture=CityFigure.Draw(-1,facing,step).texture;
            player.uvRect=facing<0?new Rect(1,0,-1,1):new Rect(0,0,1,1);
            player.rectTransform.sizeDelta=new Vector2(32,48+Mathf.Round(Mathf.Sin(t*3)));
            guest.rectTransform.anchoredPosition=new Vector2(16.6f,3.8f+.04f*Mathf.Sin(3*t))*Unit;
            bool resting=t<restUntil;
            player.rectTransform.anchoredPosition=(resting?new Vector2(-10,9.5f):position+Vector2.up*.58f)*Unit;
            player.rectTransform.localRotation=Quaternion.Euler(0,0,resting?90:0);
            cameraX=Mathf.Lerp(cameraX,Mathf.Clamp(position.x,-6,24),1-Mathf.Exp(-7*dt));
            world.anchoredPosition=new Vector2(-Mathf.Round(cameraX*Unit),-7.55f*Unit);
            float best=2.05f;
            Station near=null;
            foreach(var s in stations)
            {
                if(s.activate==null || resting) continue;
                float d=Vector2.Distance(position,new Vector2(Mathf.Clamp(position.x,s.bounds.xMin,s.bounds.xMax),
                    Mathf.Clamp(position.y,s.bounds.yMin,s.bounds.yMax)));
                if(d<best){best=d;near=s;}
            }
            if(nearest!=near)
            {
                if(nearest!=null) nearest.picture.color=Color.white;
                nearest=near;
                if(near!=null) use.GetComponentInChildren<Text>(true).text=near.title+"   ·   E / X";
            }
            guide.enabled=near==null && !resting;
            use.gameObject.SetActive(near!=null);
            if(near!=null) near.picture.color=new Color(1,1,.75f+.2f*Mathf.Sin(5*t));
        }
        private void RefreshKit(string area)
        {
            refreshAt=Time.unscaledTime+.5f;
            var state=runtime().Session.Snapshot.Profile;
            if(currentRoom==area && revision==state.Revision) return;
            currentRoom=area;
            revision=state.Revision;
            title.text=area;
            guide.text=area=="Общий зал"?"‹   Личная комната            Мастерская   ›":
                area=="Мастерская"?"‹   Общий зал":"Общий зал   ›";
            string gun=state.SelectedWeaponId=="pistol-city"?"Городской пистолет":"Пистолет";
            int armor=state.UnlockedIds.Contains(CityProgressionSession.ArmorUpgradeId)?30+CityProgressionSession.ArmorUpgradeBonus:30;
            summary.text=$"Кристаллы  {state.ConfirmedCrystals}     /     Нож  +  {gun}     /     Броня  {armor}";
            int level=state.CompletedRegionIds.Contains("city")?2:state.UnlockedIds.Count>0?1:0;
            foreach(var obj in progressItems)
            {
                var size=obj.rectTransform.sizeDelta;
                obj.texture=Texture(obj.name,(int)size.x,(int)size.y,obj.name=="rack" ?
                    (state.UnlockedIds.Contains("pistol-city")?1:0):level);
            }
        }
    }
}
