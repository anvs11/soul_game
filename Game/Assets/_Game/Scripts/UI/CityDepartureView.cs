using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class CityDepartureView : MonoBehaviour
    {
        private readonly Texture2D[] frames = new Texture2D[3];
        private RectTransform layer;
        private RectTransform scrim;
        private RectTransform canvas;
        private RawImage illustration;
        private Text heading, caption, status;
        private Button door, doorInPicture, profile, back, next, skip;
        private GameObject hallActions;
        private CityShelterRooms rooms;
        private Action start, refresh;
        private int frame;
        private bool preview, launching;

        internal bool IsOpen => layer.gameObject.activeSelf;

        internal void Initialize(Font font, Action onStart, Action onProfile, Action onRefresh, Func<Game.Core.Stage5Runtime> runtime)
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
            doorInPicture = Button("", new Vector2(0, 79), 150, Begin);
            doorInPicture.image.color = Color.clear;
            ((RectTransform)doorInPicture.transform).sizeDelta = new Vector2(150, 189);
            profile = Button("Профиль", new Vector2(-270, -209), 190, onProfile);
            back = Button("Закрыть", new Vector2(270, -209), 190, () =>
            {
                ShowShelter(false);
                refresh();
            });
            next = Button("Дальше", new Vector2(132, -209), 240, Advance);
            skip = Button("Пропустить заставку", new Vector2(-132, -209), 240, Depart);
            rooms = new CityShelterRooms(layer, runtime);
            hallActions = new GameObject("Общий зал", typeof(RectTransform));
            hallActions.transform.SetParent(layer, false);
            HallButton("Карта", new Vector2(-213, -40), 120, rooms.Map);
            HallButton("Мастерская", new Vector2(228, 43), 155, rooms.Workshop);
            HallButton("Выживший", new Vector2(-90, -100), 108, () => rooms.Hero(0));
            HallButton("", new Vector2(-90, -45), 56, () => rooms.Hero(0)).image.color = Color.clear;
            for (int i = 0; i < 4; i++)
            {
                int seat = i + 1;
                HallButton("",
                    new Vector2(127 + i * 66, -64), 57, () => rooms.Hero(seat)).image.color = Color.clear;
            }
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
            if (frame == 2) { Depart(); return; }
            frame++;
            Render();
            EventSystem.current?.SetSelectedGameObject(next.gameObject);
        }

        private void Depart()
        {
            if (launching || !IsOpen || frame == 0) return;
            launching = true;
            try
            {
                frame = 0;
                Render();
                start();
            }
            finally { launching = false; }
        }

        private void Render()
        {
            heading.text = frame switch { 0 => "Убежище", 1 => "Дорога в CITY", _ => "Высадка" };
            caption.text = frame switch
            {
                0 => "Стартовый комплект готов. Выход на улицы — через стальную дверь.",
                1 => "Машина идёт вдоль набережной к окраине города.",
                _ => "Дальше пешком. Первый бой — впереди по улице."
            };
            frames[frame] ??= CityDepartureArt.Draw(frame);
            illustration.texture = frames[frame];
            door.gameObject.SetActive(frame == 0);
            doorInPicture.gameObject.SetActive(frame == 0);
            profile.gameObject.SetActive(frame == 0);
            hallActions.SetActive(frame == 0);
            back.gameObject.SetActive(frame == 0 && preview);
            next.gameObject.SetActive(frame != 0);
            skip.gameObject.SetActive(frame != 0);
            next.GetComponentInChildren<Text>().text = frame == 2 ? "Выйти на улицу" : "Дальше";
        }

        private void LateUpdate()
        {
            if (IsOpen) Fit();
        }

        private void Fit()
        {
            if (Screen.width == 0 || Screen.height == 0) return;
            var safe = Screen.safeArea;
            scrim.sizeDelta = canvas.rect.size;
            var unitsPerPixel = new Vector2(canvas.rect.width / Screen.width, canvas.rect.height / Screen.height);
            var available = Vector2.Scale(safe.size, unitsPerPixel) - new Vector2(24, 24);
            layer.anchoredPosition = Vector2.Scale(
                safe.center - new Vector2(Screen.width * .5f, Screen.height * .5f), unitsPerPixel);
            float scale = Mathf.Clamp(Mathf.Min(available.x / 860, available.y / 528), .1f, 1);
            layer.localScale = Vector3.one * scale;
        }

        private Button Button(string label, Vector2 position, float width, Action action)
        {
            var button = Stage5PreviewView.Button(label, layer, position, action);
            ((RectTransform)button.transform).sizeDelta = new Vector2(width, 50);
            button.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(width - 12, 50);
            return button;
        }

        private Button HallButton(string label, Vector2 position, float width, Action action)
        {
            var button = Button(label, position, width, action);
            button.transform.SetParent(hallActions.transform, false);
            return button;
        }

        private void OnDestroy()
        {
            rooms?.Dispose();
            foreach (var texture in frames)
                if (texture != null) Destroy(texture);
        }
    }
}
