using System;
using System.Linq;
using Game.Contracts;
using Game.Core;
using Game.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed class CityShelterRooms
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
            Close();
        }

        internal void Map()
        {
            Clear("Карта вылазок");
            mapArt ??= CityDepartureArt.RouteMap();
            var picture = new GameObject("Маршрут пяти городов", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.rectTransform.SetParent(content.transform, false);
            picture.rectTransform.sizeDelta = new Vector2(684, 272);
            picture.rectTransform.anchoredPosition = new Vector2(0, 9);
            picture.texture = mapArt;
            picture.raycastTarget = false;
            Label("CITY — текущая вылазка", -150, 21);
        }

        internal void Hero(int seat)
        {
            Clear(seat == 0 ? "Выживший" : $"Место героя {seat}");
            if (seat == 0)
            {
                Label("Выбран для следующей вылазки", 101, 24);
                Label("Здоровье 100 · стартовый нож и пистолет", 47, 21);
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
            Label($"Кристаллы скверны · {snapshot.ConfirmedCrystals}", 133, 22);
            Label("Городской пистолет · магазин 8 → 10, урон 12", 84, 20);
            string pistol = ownsPistol
                ? (pistolSelected ? "Выбрать обычный пистолет" : "Выбрать городской пистолет")
                : "Открыть городской пистолет · 20";
            Action pistolAction;
            if (ownsPistol) pistolAction = () =>
                Apply(profile().SelectStarter(pistolSelected ? "pistol" : "pistol-city"), "Стартовое оружие сохранено");
            else pistolAction = () => Confirm("Городской пистолет", 20, "Открыть городской пистолет и выбрать его для вылазки?",
                () => Apply(profile().Buy("unlock-city-pistol"), "Городской пистолет открыт и выбран"));
            Stage5PreviewView.Button(pistol, content.transform, Vector2.up * 42, pistolAction);
            int maxArmor = 30 + CityProgressionSession.ArmorUpgradeBonus;
            Label(ownsArmor ? $"Броня улучшена · максимум {maxArmor}" : $"Усилить броню · 30 → {maxArmor}", -14, 20);
            var armor = Stage5PreviewView.Button(ownsArmor ? "Улучшение установлено" :
                $"Усилить броню · {CityProgressionSession.ArmorUpgradePrice}", content.transform, Vector2.down * 55,
                () => Confirm("Усилить броню", CityProgressionSession.ArmorUpgradePrice,
                    $"Повысить максимум брони до {maxArmor}?",
                    () => Apply(profile().Buy(CityProgressionSession.ArmorUpgradeId), "Броня усилена")));
            armor.interactable = !ownsArmor;
            Label(notice, -115, 18);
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
            var back = Stage5PreviewView.Button("В общий зал", content.transform, Vector2.down * 189, Close);
            EventSystem.current?.SetSelectedGameObject(back.gameObject);
        }

        private void Label(string value, float y, int size) =>
            Stage5PreviewView.Label(value, content.transform, Vector2.up * y, new Vector2(700, 58), size);

        internal void Close() => panel.gameObject.SetActive(false);
        internal void Dispose() { if (mapArt != null) UnityEngine.Object.Destroy(mapArt); }
    }
}
