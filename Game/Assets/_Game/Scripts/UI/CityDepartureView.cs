using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class CityDepartureView : MonoBehaviour
    {
        private readonly CityTravelStrip travel=new CityTravelStrip();
        private float clock;
        private Action afterRescue;
        internal bool IsRescuing => frame==3 && IsOpen;
        internal void BeginRescue(Action completed)
        {
            if(launching||IsRescuing)return;
            ShowShelter(true); afterRescue=completed; frame=3;clock=0;Render();
            EventSystem.current?.SetSelectedGameObject(skip.gameObject);
        }
        private float Length => frame==1?3.5f:frame==2?2.5f:6f;
        private RectTransform layer;
        private RectTransform scrim;
        private RectTransform canvas;
        private RawImage illustration;
        private Text heading, caption, status;
        private Button door, profile, back, next, skip;
        private ShelterWalk walk;
        private Text area, kit;
        private CityShelterRooms rooms;
        private Action start, refresh;
        private int frame;
        private bool preview, launching;
        private Game.Input.LocalInputSource input;
        private int changedFrame;
        private bool restoreNavigation;

        internal bool IsOpen => layer.gameObject.activeSelf;

        internal void Initialize(Font font, Action onStart, Action onProfile, Action onRefresh, Func<Game.Core.Stage5Runtime> runtime, Func<RectTransform> profilePanel)
        {
            start = onStart;
            refresh = onRefresh;
            scrim = Stage5PreviewView.Panel("Фон убежища", transform);
            scrim.GetComponent<Image>().color = new Color32(14, 22, 26, 255);
            scrim.gameObject.SetActive(false);
            layer = Stage5PreviewView.Panel("Убежище и выезд", transform);
            canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
            layer.sizeDelta = new Vector2(860, 528);
            layer.GetComponent<Image>().color = new Color32(18, 29, 34, 255);
            heading = Label("Заголовок", Vector2.up * 225, new Vector2(820, 52), 35);
            caption = Label("Действие", Vector2.down * 157, new Vector2(815, 52), 22);
            status = Label("Состояние", Vector2.down * 239, new Vector2(815, 34), 17);
            var picture = new GameObject("Иллюстрация", typeof(RectTransform), typeof(RawImage));
            illustration = picture.GetComponent<RawImage>();
            illustration.rectTransform.SetParent(layer, false);
            illustration.rectTransform.anchoredPosition = new Vector2(0, 29);
            illustration.rectTransform.sizeDelta = new Vector2(804, 324);
            illustration.raycastTarget = false;
            door = Button("Через дверь в CITY", new Vector2(0, -209), 310, Begin);
            profile = Button("Профиль", new Vector2(-270, -209), 190, onProfile);
            back = Button("Закрыть", new Vector2(270, -209), 190, () =>
            {
                ShowShelter(false);
                refresh();
            });
            next = Button("Дальше", new Vector2(132, -209), 240, Advance);
            skip = Button("Пропустить заставку", new Vector2(-132, -209), 240, Depart);
            rooms = new CityShelterRooms(layer, runtime);
            var view=new GameObject("Подвал CITY",typeof(RectTransform));
            view.SetActive(false);
            view.transform.SetParent(layer,false);
            layer.gameObject.SetActive(false);
            input=layer.gameObject.AddComponent<Game.Input.LocalInputSource>();
            input.Configure(Resources.Load<Game.Input.ShelterBindings>("ShelterBindings").actions);
            walk=view.AddComponent<ShelterWalk>();
            area=Label("Комната",new Vector2(-335,286),new Vector2(335,44),27);
            area.color=CityPixels.Tint(0xffcd83);
            kit=Label("Комплект",new Vector2(164,286),new Vector2(670,42),20);
            walk.Build(rooms,runtime,Begin,onProfile,profilePanel,area,kit);
            layer.gameObject.SetActive(false);

            Text Label(string name, Vector2 position, Vector2 size, int fontSize)
            {
                var label = Stage5PreviewView.Label(name, layer, position, size, fontSize);
                label.font = font;
                return label;
            }
        }

        internal void ShowPreview()
        {
            preview = true;
            ShowShelter(true);
            refresh();
        }

        internal void ShowShelter(bool visible)
        {
            if (IsOpen == visible) return;
            if(EventSystem.current!=null)
            {
                if(visible) restoreNavigation=EventSystem.current.sendNavigationEvents;
                EventSystem.current.sendNavigationEvents=visible?false:restoreNavigation;
            }
            scrim.gameObject.SetActive(visible);
            layer.gameObject.SetActive(visible);
            frame = 0;
            rooms.Close();
            if (visible)
            {
                scrim.SetAsLastSibling();
                layer.SetAsLastSibling();
                Fit();
                Render();
                EventSystem.current?.SetSelectedGameObject(door.gameObject);
            }
        }

        internal void SetStatus(string message) => status.text = message;

        internal void Begin()
        {
            if (!IsOpen || frame != 0 || launching) return;
            Advance();
        }

        private void Advance()
        {
            if (frame >= 2) { Depart(); return; }
            clock=0;
            frame++;
            rooms.Close();
            Render();
            EventSystem.current?.SetSelectedGameObject(next.gameObject);
        }

        private void Depart()
        {
            if (launching || !IsOpen || frame == 0) return;
            launching = true;
            try
            {
                if(frame==3){var done=afterRescue;afterRescue=null;ShowShelter(false);done?.Invoke();return;}
                frame = 0;
                Render();
                start();
            }
            finally { launching = false; }
        }

        private void Render()
        {
            heading.text = frame switch { 0 => "Убежище", 1 => "Дорога в CITY", 3 => "Дорога домой", _ => "Высадка" };
            caption.text = frame switch
            {
                0 => "Стартовый комплект готов. Выход на улицы — через стальную дверь.",
                1 => "Машина идёт вдоль набережной к окраине города.",
                3 => "Свои рядом. Сквозь дрёму видны огни мастерской.",
                _ => "Дальше пешком. Первый бой — впереди по улице."
            };
            changedFrame=Time.frameCount;
            bool home=frame==0;
            heading.gameObject.SetActive(!home);
            caption.gameObject.SetActive(!home);
            illustration.gameObject.SetActive(!home);
            if(!home)
            {
                illustration.texture=travel.Draw(frame,clock/Length);
            }
            layer.sizeDelta=home ? new Vector2(1024,654) : new Vector2(860,528);
            status.rectTransform.anchoredPosition=Vector2.down*(home?315:239);
            foreach(var button in new[]{door,profile,back})
            {
                var rect=(RectTransform)button.transform;
                rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-280);
            }
            area.gameObject.SetActive(home);
            kit.gameObject.SetActive(home);
            door.gameObject.SetActive(home);
            profile.gameObject.SetActive(home);
            walk.gameObject.SetActive(home);
            Fit();
            back.gameObject.SetActive(frame == 0 && preview);
            next.gameObject.SetActive(frame==1||frame==2);
            skip.gameObject.SetActive(frame != 0);
            next.GetComponentInChildren<Text>().text = frame == 2 ? "Выйти на улицу" : "Дальше";
        }

        private void LateUpdate()
        {
            if(!IsOpen) return;
            Fit();
            if(frame==0 || Time.frameCount==changedFrame) return;
            var cmd=input.ReadCommand();
            if(cmd.InteractPressed){Advance();return;}
            if(cmd.PausePressed){Depart();return;}
            clock+=Time.unscaledDeltaTime;
            if(clock>=Length){Advance();return;}
            illustration.texture=travel.Draw(frame,clock/Length);
        }

        private void Fit()
        {
            if (Screen.width == 0 || Screen.height == 0) return;
            var safe = Screen.safeArea;
            scrim.sizeDelta = canvas.rect.size+Vector2.one*1024;
            var unitsPerPixel = new Vector2(canvas.rect.width / Screen.width, canvas.rect.height / Screen.height);
            var available = Vector2.Scale(safe.size, unitsPerPixel) - new Vector2(24, 24);
            layer.anchoredPosition = Vector2.Scale(
                safe.center - new Vector2(Screen.width * .5f, Screen.height * .5f), unitsPerPixel);
            float scale = Mathf.Clamp(Mathf.Min(available.x / layer.sizeDelta.x, available.y / layer.sizeDelta.y), .1f, 2);
            layer.localScale = Vector3.one * scale;
        }

        private Button Button(string label, Vector2 position, float width, Action action)
        {
            var button = ShelterEnamel.Make(label, layer, position, action);
            ((RectTransform)button.transform).sizeDelta = new Vector2(width, 50);
            button.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(width - 12, 50);
            return button;
        }

        private void OnDestroy()
        {
            if(layer!=null && IsOpen && EventSystem.current!=null)
                EventSystem.current.sendNavigationEvents=restoreNavigation;
            rooms?.Dispose();
            travel.Dispose();
        }
    }
}
