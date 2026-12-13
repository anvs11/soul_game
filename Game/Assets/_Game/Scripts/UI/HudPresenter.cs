using System;
using Game.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class HudPresenter : MonoBehaviour
    {
        private IPlayerCombatSource source;
        private readonly Image[] fills = new Image[3];
        private readonly Text[] labels = new Text[3];
        private RectTransform safeRoot;
        private Rect lastSafeArea;
        private Text state;
        private Text encounter;
        private string hint;
        public void SetHint(string value) { hint=value; if (IsBound) Render(source.ReadSnapshot()); }
        public bool IsBound => source != null;
        public CombatSnapshot LastSnapshot { get; private set; }

        public void Bind(IPlayerCombatSource value)
        {
            Unbind();
            if (value == null) throw new ArgumentNullException(nameof(value));
            EnsureView();
            source = value;
            source.Changed += Render;
            Render(source.ReadSnapshot());
        }

        public void Unbind()
        {
            if (source != null) source.Changed -= Render;
            source = null;
            if (encounter != null) encounter.text = "";
            if (state != null) state.text = "HUD: герой не подключён";
            for (int i = 0; i < 3; i++)
            {
                if (fills[i] != null) fills[i].rectTransform.anchorMax = new Vector2(0, 1);
                if (labels[i] != null) labels[i].text = "—";
            }
        }

        public void SetEncounter(string text)
        {
            EnsureView();
            if (encounter == null)
            {
                encounter = Label("Encounter", safeRoot);
                var rect = encounter.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(20, -140);
                rect.sizeDelta = new Vector2(340, 55);
            }
            encounter.text = text;
        }
        private Image bossFill;
        private Text bossCaption;
        internal void BossBar(Game.AI.CityHeavyBoss boss, bool practice)
        {
            if (!boss.isActiveAndEnabled || boss.IsDead)
            {
                if (bossCaption != null) bossCaption.transform.parent.gameObject.SetActive(false);
                return;
            }
            if (bossCaption == null)
            {
                var bar = Rect("CityBossHP",safeRoot);
                bar.anchorMin = new Vector2(.31f,1);
                bar.anchorMax = new Vector2(.69f,1);
                bar.offsetMin = new Vector2(0,-178);
                bar.offsetMax = new Vector2(0,-124);
                var bg = bar.gameObject.AddComponent<Image>();
                bg.raycastTarget = false;
                bg.color = new Color(.035f,.055f,.065f,.92f);
                var fill = Rect("HP",bar);
                Stretch(fill);
                bossFill = fill.gameObject.AddComponent<Image>();
                bossFill.raycastTarget = false;
                bossFill.color = new Color(.71f,.18f,.12f);
                for (int i=1;i<=2;i++)
                {
                    var tick = Rect(i==1?"200":"400",bar);
                    tick.anchorMin = new Vector2(i/3f,0);
                    tick.anchorMax = new Vector2(i/3f,.23f);
                    tick.offsetMin = new Vector2(-2,0);
                    tick.offsetMax = new Vector2(2,0);
                    tick.gameObject.AddComponent<Image>().raycastTarget = false;
                }
                bossCaption = Label("Phase",bar);
                Stretch(bossCaption.rectTransform);
                bossCaption.resizeTextForBestFit = true;
            }
            bossCaption.transform.parent.gameObject.SetActive(true);
            var hp = boss.GetComponent<Game.Actors.DamageReceiver>();
            bossFill.rectTransform.anchorMax = new Vector2(hp.Health/hp.MaxHealth,.13f);
            string title = HomeScreen.PracticeBossNames[boss.District];
            bossCaption.text = $"{title} · {hp.Health:0}/600 · стадия {boss.Stage}" +
                (practice ? $"\n{boss.ActionLabel} · очередь {boss.Pending}" +
                (boss.Coverage>0 ? $" · пол {boss.Coverage:P0}" : "") : "");
        }
        private void OnDisable() => Unbind();
        private void OnDestroy() => Unbind();
        private void Awake() { EnsureView(); Unbind(); }
        private void Update() { if (safeRoot != null && lastSafeArea != Screen.safeArea) ApplySafeArea(); }

        private void Render(CombatSnapshot snapshot)
        {
            LastSnapshot = snapshot;
            SetBar(0, snapshot.Health, snapshot.MaxHealth, $"Здоровье {snapshot.Health:0}/{snapshot.MaxHealth:0}");
            SetBar(1, snapshot.Armor, snapshot.MaxArmor, $"Броня {snapshot.Armor:0}/{snapshot.MaxArmor:0}");
            bool bow=source is Game.Actors.PlayerCombatFacade actor &&
                actor.TryGetComponent<Game.Combat.WeaponController>(out var controller) &&
                controller.Family==Game.Combat.CityFirearm.Bow;
            SetBar(2, snapshot.IsMelee ? snapshot.Stamina : snapshot.Magazine,
                snapshot.IsMelee ? snapshot.MaxStamina : snapshot.MagazineCapacity,
                snapshot.IsMelee ? $"Выносливость {snapshot.Stamina:0}/{snapshot.MaxStamina:0}"
                    : (bow?"Стрелы ":"Патроны ")+$"{snapshot.Magazine} / {snapshot.ReserveAmmo}" + (snapshot.IsReloading ? " · перезарядка" : ""));
            state.text = snapshot.IsDead ? "Герой погиб. Остановите Play для нового теста."
                : hint ?? "Проверка S1-03 · WASD: движение · Space: атака · Q: смена оружия\nВыход, итог и мобильные кнопки подключаются следующим этапом.";
        }

        private void SetBar(int index, float value, float maximum, string text)
        {
            float ratio = maximum > 0 ? Mathf.Clamp01(value / maximum) : 0;
            fills[index].rectTransform.anchorMax = new Vector2(ratio, 1);
            labels[index].text = text;
        }

        private void EnsureView()
        {
            if (safeRoot != null) return;
            var canvasObject = new GameObject("CombatHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            safeRoot = Rect("SafeArea", canvasObject.transform);
            ApplySafeArea();
            Color[] colors = { new Color(.65f, .15f, .15f), new Color(.2f, .4f, .7f), new Color(.2f, .6f, .3f) };
            for (int i = 0; i < 3; i++)
            {
                var bar = Rect("Bar" + i, safeRoot);
                bar.anchorMin = bar.anchorMax = new Vector2(0, 1);
                bar.pivot = new Vector2(0, 1);
                bar.anchoredPosition = new Vector2(20, -20 - i * 38);
                bar.sizeDelta = new Vector2(340, 30);
                var background = bar.gameObject.AddComponent<Image>();
                background.color = new Color(.08f, .08f, .08f, .85f);
                background.raycastTarget = false;
                var fill = Rect("Fill", bar);
                Stretch(fill);
                fills[i] = fill.gameObject.AddComponent<Image>();
                fills[i].color = colors[i];
                fills[i].raycastTarget = false;
                labels[i] = Label("Label", bar);
                Stretch(labels[i].rectTransform);
            }
            state = Label("State", safeRoot);
            state.rectTransform.anchorMin = new Vector2(0, 0);
            state.rectTransform.anchorMax = new Vector2(1, 0);
            state.rectTransform.pivot = new Vector2(.5f, 0);
            state.rectTransform.anchoredPosition = new Vector2(0, 15);
            state.rectTransform.sizeDelta = new Vector2(-30, 65);
        }

        private void ApplySafeArea()
        {
            lastSafeArea = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safeRoot.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static Text Label(string name, Transform parent)
        {
            var text = Rect(name, parent).gameObject.AddComponent<Text>();
            text.font = UiFont.Default;
            text.fontSize = 18; text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return text;
        }
    }
}
