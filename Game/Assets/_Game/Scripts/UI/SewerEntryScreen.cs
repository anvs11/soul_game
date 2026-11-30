using System;
using UnityEngine;

namespace Game.UI
{
    internal sealed class SewerEntryScreen
    {
        private readonly RectTransform panel;
        internal bool IsOpen => panel.gameObject.activeSelf;

        internal SewerEntryScreen(RectTransform root, string firearm, Action confirm, Action cancel)
        {
            panel = Stage5PreviewView.Panel("Спуск в канализацию", root);
            panel.sizeDelta = new Vector2(490, 355);
            Stage5PreviewView.Label("Условия спуска", panel, Vector2.up * 91, new Vector2(445, 140), 21).text =
                $"Канализация · 4-1 → 4-5\nНож, {firearm.ToLowerInvariant()} и факел.\nБроня обнулится. Оружие и патроны переходят с вами.\nАптечки останутся на крыше.";
            Stage5PreviewView.Button("Спуститься", panel, Vector2.down * 27, confirm);
            Stage5PreviewView.Button("Остаться на крыше", panel, Vector2.down * 104, cancel);
            Show(false);
        }

        internal void Show(bool visible) => panel.gameObject.SetActive(visible);
    }
}
