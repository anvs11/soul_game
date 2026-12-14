using System;
using System.Linq;
using Game.Contracts;
using Game.Core;
using Game.Combat;
using Game.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed partial class CityShelterRooms
    {
        private readonly Func<Stage5Runtime> profile;
        private readonly RectTransform panel;
        private GameObject content;
        private Texture2D mapArt;
        private string notice;

        internal CityShelterRooms(RectTransform parent, Func<Stage5Runtime> runtime)
        {
            profile = runtime;
            panel = Stage5PreviewView.Panel("Комнаты убежища", parent);
            panel.sizeDelta = new Vector2(816, 484);
            var shade=Stage5PreviewView.Panel("Фон карточки",panel);
            shade.sizeDelta=new Vector2(1120,700);
            shade.GetComponent<Image>().color=new Color(.025f,.04f,.05f,.83f);
            var border=Stage5PreviewView.Panel("Рамка",panel);
            border.sizeDelta=panel.sizeDelta;
            border.GetComponent<Image>().color=CityPixels.Tint(0x85664c);
            var card=Stage5PreviewView.Panel("Карточка",panel);
            card.sizeDelta=panel.sizeDelta-Vector2.one*6;
            card.GetComponent<Image>().color=CityPixels.Tint(0x17252b);
            var line=Stage5PreviewView.Panel("Разделитель",panel);
            line.sizeDelta=new Vector2(700,2);
            line.anchoredPosition=Vector2.up*163;
            line.GetComponent<Image>().color=CityPixels.Tint(0x466062);
            Close();
        }

        internal RectTransform Active => panel.gameObject.activeInHierarchy ? panel : null;

        internal void Memories(string title)
        {
            Clear(title);
            var state=profile().Session.Snapshot.Profile;
            bool cleared=state.CompletedRegionIds.Contains("city");
            bool improved=state.UnlockedIds.Count>0;
            bool city=state.UnlockedIds.Contains("pistol-city");
            if(title=="Снаряжение")
            {
                Label(city?"Нож · пистолет · городской пистолет":"Нож · пистолет",72,24);
                Label(HasArmor()?"Усиленная броня":"Базовая броня",12,22);
                Stage5PreviewView.Button("К верстаку",content.transform,Vector2.down*80,Workshop);
                return;
            }
            if(title=="Цветок")
            {
                Label("Земля увлажнена",64,24);
                Label(cleared?"На стебле раскрылся первый цветок.":improved?
                    "После первого улучшения появились новые листья.":"Молодой росток тянется к лампе.",0,21);
                return;
            }
            Label(title=="Трофеи" ? "Полка выжившего" : "Фотографии из убежища",104,24);
            Label(improved?"Первое улучшение комплекта":"Здесь появится память о первом улучшении.",42,21);
            Label(cleared?"CITY пройден · эвакуация с крыши":"Завершите CITY, чтобы открыть воспоминание о крыше.",-15,21);
            if(state.UnlockedIds.Contains(SewerEntryService.BlueprintId)) Label("Канализация · Герметичный механизм",-73,20);
        }

        internal void Map()
        {
            Clear("Карта вылазок");
            mapArt ??= CityDepartureArt.RouteMap();
            var picture = new GameObject("Маршрут пяти городов", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.rectTransform.SetParent(content.transform, false);
            picture.rectTransform.sizeDelta = new Vector2(684, 272);
            picture.rectTransform.anchoredPosition = new Vector2(0, 15);
            picture.texture = mapArt;
            picture.raycastTarget = false;
            Label("CITY — текущая вылазка", -150, 21);
#if !CITY_WEB_RELEASE
            if(profile().Session.Snapshot.Profile.CompletedRegionIds.Contains("city"))
                Label("Ранчо открыто в меню «Карта города»",-117,17);
#endif
        }

        internal void Hero(int seat)
        {
            Clear(seat == 0 ? "Выживший" : $"Место героя {seat}");
            if (seat == 0)
            {
                Label("Выбран для следующей вылазки", 101, 24);
                string gun=profile().Session.Snapshot.Profile.SelectedWeaponId=="pistol-city"?"городской пистолет":"пистолет";
                Label("Здоровье 100 · нож и "+gun, 47, 21);
                Label("Базовый облик · житель города, переживший первую волну", -95, 19);
                int armor = HasArmor() ? 30 + CityProgressionSession.ArmorUpgradeBonus : 30;
                Label($"Броня {armor} · выносливость 100", 3, 21);
                Label("Суперспособность отсутствует", -41, 20);
                return;
            }
            Label("Герой недоступен", 82, 24);
            Label("Описание, характеристики и условия открытия появятся с каталогом героев.", 13, 20);
        }

        internal void Workshop()
        {
            notice = " ";
            RenderWorkshop();
        }

        private void RenderWorkshop()
        {
            Clear("Мастерская");
            var snapshot = profile().Session.Snapshot.Profile;
            bool ownsPistol = snapshot.UnlockedIds.Contains("pistol-city");
            bool pistolSelected = snapshot.SelectedWeaponId == "pistol-city";
            bool ownsArmor = HasArmor();
            int funds=snapshot.ConfirmedCrystals;
            Stage5PreviewView.Icon(content.transform,CityIcons.Get("Anvil"),new Vector2(-177,195),48);
            var balance=Stage5PreviewView.Label("Баланс",content.transform,new Vector2(273,195),new Vector2(230,44),20);
            balance.text=$"Кристаллы · {funds}";
            balance.color=CityPixels.Tint(0x9fe0dd);
            string pistol = ownsPistol
                ? (pistolSelected ? "Выбрать обычный пистолет" : "Выбрать городской пистолет")
                : "Открыть городской пистолет · 20";
            Action pistolAction;
            if (ownsPistol) pistolAction = () =>
                Apply(profile().SelectStarter(pistolSelected ? "pistol" : "pistol-city"), "Стартовое оружие сохранено");
            else pistolAction = () => Confirm("Городской пистолет", 20, "Открыть городской пистолет и выбрать его для вылазки?",
                () => Apply(profile().Buy("unlock-city-pistol"), "Городской пистолет открыт и выбран"));
            Upgrade(-191,"Gun","Городской пистолет","магазин 8 → 10   ·   урон 12",pistol,pistolAction,
                ownsPistol?0:20,pistolSelected);
            int maxArmor = 30 + CityProgressionSession.ArmorUpgradeBonus;
            Upgrade(191,"Armor","Усиление брони",$"броня 30 → {maxArmor}",ownsArmor ? "Улучшение установлено" :
                $"Усилить броню · {CityProgressionSession.ArmorUpgradePrice}",
                () => Confirm("Усилить броню", CityProgressionSession.ArmorUpgradePrice,
                    $"Повысить максимум брони до {maxArmor}?",
                    () => Apply(profile().Buy(CityProgressionSession.ArmorUpgradeId), "Броня усилена")),
                ownsArmor?0:CityProgressionSession.ArmorUpgradePrice,ownsArmor,ownsArmor);
            Label(notice, -137, 18);
            var modules=Stage5PreviewView.Button("Модули CITY",content.transform,new Vector2(-270,-189),Modules);
            ((RectTransform)modules.transform).sizeDelta=new Vector2(188,50);
            var evolve=Stage5PreviewView.Button("Развитие оружия",content.transform,new Vector2(270,-189),
                ()=>Develop(CityFamily.Knife,CityTier.II));
            ((RectTransform)evolve.transform).sizeDelta=new Vector2(188,50);
            evolve.GetComponentInChildren<Text>().rectTransform.sizeDelta=new Vector2(184,48);

            void Upgrade(int x,string id,string title,string stats,string caption,Action action,int price,bool equipped,bool installed=false)
            {
                var tile=Stage5PreviewView.Panel(title,content.transform);
                tile.sizeDelta=new Vector2(364,254);
                tile.anchoredPosition=new Vector2(x,18);
                var edge=tile.GetComponent<Image>();
                edge.color=CityPixels.Tint(equipped?0xffbd63:0x986040);
                var shadow=tile.gameObject.AddComponent<Shadow>();
                shadow.effectDistance=new Vector2(4,-5);
                var metal=Stage5PreviewView.Panel("Сталь",tile);
                metal.sizeDelta=tile.sizeDelta-Vector2.one*6;
                metal.GetComponent<Image>().color=CityPixels.Tint(0x22343a);
                Stage5PreviewView.Icon(tile,CityIcons.Get(id),Vector2.up*46,84);
                void Row(string text,int y,int size,int tint)
                {
                    var label=Stage5PreviewView.Label(text,tile,Vector2.up*y,new Vector2(352,32),size);
                    label.text=text;
                    label.color=CityPixels.Tint(tint);
                }
                Row(title,101,22,0xffd69a);
                Row(stats,-10,19,0xfff0d7);
                Row(funds<price?$"Не хватает {price-funds}":price==0?"Уже приобретено":$"{price} кристаллов",
                    -43,18,funds<price?0xff947c:0x9ad5bf);
                var button=Stage5PreviewView.Button(caption,tile,Vector2.down*88,action);
                button.interactable=!installed&&funds>=price;
                if(funds<price) tile.gameObject.AddComponent<CanvasGroup>().alpha=.72f;
                var hint=Stage5PreviewView.Label("Описание",tile,Vector2.down*156,new Vector2(348,36),17);
                hint.text=id=="Gun"?"Два дополнительных выстрела":"Ещё пять единиц защиты";
                hint.gameObject.SetActive(false);
                var events=tile.gameObject.AddComponent<EventTrigger>();
                void Hover(EventTriggerType trigger,bool active)
                {
                    var entry=new EventTrigger.Entry {eventID=trigger};
                    entry.callback.AddListener(_=>hint.gameObject.SetActive(active && string.IsNullOrWhiteSpace(notice)));
                    events.triggers.Add(entry);
                }
                Hover(EventTriggerType.PointerEnter,true);
                Hover(EventTriggerType.PointerExit,false);
                if(equipped && !string.IsNullOrWhiteSpace(notice) && notice.Contains(id=="Gun"?"пистолет":"Броня"))
                    tile.gameObject.AddComponent<WorkshopPulse>();
                var colors=button.colors;
                colors.selectedColor=new Color(1.7f,1.55f,1.15f);
                button.colors=colors;
            }
        }

        private void Modules()
        {
            Clear("Модули CITY");
            var session=profile().Session;
            var state=session.Snapshot.Profile;
            Label($"Один модуль на вылазку   ·   {state.ConfirmedCrystals} кристаллов",139,19);
            Row(CityModule.Standard,"Стандарт","Без модификаций",88);
            Row(CityModule.Handling,"Баланс","Комбо быстрее, дольше оглушение,\nточнее очередь и дробь, сильнее лук",30);
            Row(CityModule.Fire,"Огонь","Горение · 3 тика по 2", -24);
            Row(CityModule.Piercing,"Пробитие","До +50% по броне и щиту патруля", -79);
            Row(CityModule.Toxic,"Токсин","−20% сразу, затем 5 тиков по 2", -133);
            void Row(CityModule mod,string name,string detail,int y)
            {
                string id="mod-"+mod;
                int price=CityProgressionSession.ModulePrice(id);
                bool owns=price==0 || state.UnlockedIds.Contains(id);
                bool active=session.SelectedModule==mod;
                string status=active?"Установлено":owns?"Выбрать":price+" кр.";
                var text=Stage5PreviewView.Label(name,content.transform,new Vector2(173,y),new Vector2(413,56),17);
                text.text=detail;
                var button=Stage5PreviewView.Button(name+" · "+status,content.transform,new Vector2(-211,y),()=>
                {
                    if(owns) Apply(session.SelectModule(mod),"Модуль выбран");
                    else Confirm(name,price,"Открыть и установить модуль «"+name+"»?",
                        ()=>Apply(profile().Buy(id),"Модуль открыт и установлен"));
                });
                button.interactable=!active && (owns || state.ConfirmedCrystals>=price);
            }
        }

        private void Confirm(string title, int price, string description, Action buy)
        {
            Clear(title);
            Label(description, 92, 23);
            int balance = profile().Session.Snapshot.Profile.ConfirmedCrystals;
            Label($"Цена {price} · баланс {balance}", 33, 22);
            if (balance < price) Label($"Не хватает {price - balance} кристаллов", -25, 20);
            else Stage5PreviewView.Button("Подтвердить", content.transform, Vector2.down * 37, buy);
            Stage5PreviewView.Button("Назад к верстаку", content.transform, Vector2.down * 109, RenderWorkshop);
        }

        private void Apply(ProgressionResult result, string success)
        {
            notice = result.Failure == ProgressionFailure.None ? success : Stage5Runtime.Describe(result.Failure);
            RenderWorkshop();
        }

        private bool HasArmor() => profile().Session.Snapshot.Profile.UnlockedIds.Contains(CityProgressionSession.ArmorUpgradeId);

        private void Clear(string title)
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            if (content != null) { content.SetActive(false); UnityEngine.Object.Destroy(content); }
            content = new GameObject("Содержимое", typeof(RectTransform));
            content.transform.SetParent(panel, false);
            Label(title, 195, 32);
            var back = Stage5PreviewView.Button("Закрыть", content.transform, Vector2.down * 189, Close);
            EventSystem.current?.SetSelectedGameObject(back.gameObject);
        }

        private void Label(string value, float y, int size)
        {
            var label=Stage5PreviewView.Label(value,content.transform,Vector2.up*y,new Vector2(700,58),size);
            label.text=value;
            if(size>=30) label.color=CityPixels.Tint(0xffcd83);
        }

        internal void Close() => panel.gameObject.SetActive(false);
        internal void Dispose() { if (mapArt != null) UnityEngine.Object.Destroy(mapArt); }
    }

    internal sealed class WorkshopPulse : MonoBehaviour
    {
        private float time;
        private void Update()
        {
            time=Mathf.Min(1,time+Time.unscaledDeltaTime*3);
            transform.localScale=Vector3.one*(1+.04f*Mathf.Sin(time*Mathf.PI));
            if(time>=1) enabled=false;
        }
    }
}
