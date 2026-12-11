from pathlib import Path
root=Path(__file__).resolve().parent.parent
base=root/'Game/Assets/_Game'
def edit(name,old,new):
 p=base/name;s=p.read_text(encoding='utf-8-sig');assert old in s,(name,old);p.write_text(s.replace(old,new,1),encoding='utf-8')
def create(name,s):
 p=base/name;assert not p.exists(),name;p.write_text(s,encoding='utf-8')
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md'
p.write_text(p.read_text(encoding='utf-8')+'''

## S3-06A — проверенная интеграция передачи07fa645

16 ноября2026. Получены S3-01/03/05 У1 и исходники по07fa645. Локальное слияние6450940 сохранило последние личные планы при двух add/add-конфликтах. Генератор соответствует прежнему контракту выбора модулей. Текущий новый запрос явно требует его интеграции, поэтому StreetRun обозначается прототипом seed-маршрута. Постоянная многокомнатная география из STREET_MAP_AND_BOSS_STRATEGY остаётся целевым дальнейшим направлением и передаётся У1 как обязательное уточнение.

Сначала добавить StreetCatalogAsset в Resources с6 ссылками на действительные Unity-данные. StreetGenerationAdapter копирует данные в StageCatalog и проверяет весь каталог, включая Entry/Rest, через одно-модульные повторённые контрольные layouts. TryGenerate обрабатывает пустой seed новым Guid-derived int, целое invariant int32 сохраняется, неверный ввод отклоняется. Ошибки формы перехватываются до загрузки. Успешный результат повторно валидируется, затем преобразуется в StreetRoute. RunCoordinator.StartGeneratedStreetRun(result,catalog) принимает только валидные результаты и хранит метаданные результата одной попытки. Старый fixed API остаётся для прежних проверок.

Добавить поле seed в Home рядом с кнопкой StreetRun, сообщения об ошибке выводить в существующем Status. Поле скрывается на результате. HUD показывает seed/G1/C1/сегмент и признак fallback, полная диагностическая причина доступна в логе и RunCoordinator.StreetGeneration.Diagnostic. Опубликованный режим называется прототипом выбора модулей.

Редактор Stage3GenerationSetup создаёт единственный Resources/StreetCatalog.asset и экспорт Game/Docs/Exports/S3_STREET_CATALOG.json по schema1 У1 с entry/exit как [x,y], spawnCells как объекты{x,y}, версиями1/1. Старый физический экспорт сохраняется. Python reference У1 строго проверяет экспорт и1000 seed, затем новые EditMode вызывают production C# sweep на том же JSON, сравнивают snapshot Unity-каталога и экспорта, проверяют неизменяемость, ошибочные seed/каталог и естественный fallback из64 закрытых альтернатив. PlayMode использует настоящий Home для отрицательного ввода, отказа повреждённому боссу до старта, детерминированного повторного seed и полного пути5 выбранных Id. Старые fixed StreetRunTests явно запускают фиксированный API, их прежние assertions сохраняются. Все Generation tests и полные наборы выполнить в разрешённом Unity, XML/логи в новой папке.

Идемпотентность: новые пути проверяются до создания, ресурсы не перезаписываются. Сохраняются чужие изменения/неуспешные логи, локальные коммиты только явных путей. Передача S3_06_RUNTIME_HANDOFF укажет hashУ1, API, экспорт/SHA, реальные числа и открытые ручные/платформенные условия. Отправка в GitHub требует отдельного поручения.
''',encoding='utf-8')
create('Scripts/Street/StreetCatalogAsset.cs','''using UnityEngine;
namespace Game.Street
{
    public sealed class StreetCatalogAsset : ScriptableObject
    {
        public StreetModuleDefinition[] Modules;
    }
}
''')
create('Scripts/Street/StreetGenerationAdapter.cs','''using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Generation;
namespace Game.Street
{
    public static class StreetGenerationAdapter
    {
        public static StageCatalog BuildCatalog(StreetModuleDefinition[] definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            var modules = new List<ModuleDescriptor>();
            foreach (var data in definitions)
            {
                if (data == null || data.Prefab == null) throw new ArgumentException("Module data or prefab is missing.");
                if (!Enum.IsDefined(typeof(StreetModuleKind), data.Kind)) throw new ArgumentException("Invalid module kind.");
                if (data.SpawnCells == null) throw new ArgumentException("SpawnCells is missing for " + data.Id);
                var cells = new List<Cell>();
                foreach (var cell in data.SpawnCells) cells.Add(new Cell(cell.x, cell.y));
                modules.Add(new ModuleDescriptor(data.Id, (ModuleKind)data.Kind, data.Width, data.Height,
                    data.Walkable, new Cell(data.Entry.x, data.Entry.y), new Cell(data.Exit.x, data.Exit.y), cells));
            }
            return new StageCatalog(modules);
        }
        public static bool TryGenerate(string seedText, StageCatalog catalog, out GenerationResult result, out string error)
        {
            result = null;
            error = "";
            int seed;
            if (string.IsNullOrWhiteSpace(seedText)) seed = Guid.NewGuid().GetHashCode();
            else if (!int.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
            {
                error = "Seed должен быть целым числом от -2147483648 до 2147483647.";
                return false;
            }
            try
            {
                result = new RunGenerator().Generate(seed, catalog, 1, 1);
                if (!result.IsSuccess) { error = "Маршрут недоступен: " + result.Diagnostic; return false; }
                var validation = new LayoutValidator().Validate(result.Layout, catalog);
                if (!validation.IsValid) { error = "Маршрут отклонён: " + string.Join(" | ", validation.Reasons); return false; }
                ToRoute(result.Layout);
                return true;
            }
            catch (ArgumentException exception)
            {
                error = "Ошибка каталога: " + exception.Message;
                return false;
            }
        }
        public static StreetRoute ToRoute(RunLayout layout)
        {
            var ids = new List<string>();
            foreach (var segment in layout.Segments) ids.Add(segment.ModuleId);
            return new StreetRoute(ids);
        }
    }
}
''')
edit('Scripts/Core/RunCoordinator.cs','using Game.Street;', 'using Game.Street;\nusing Game.Generation;')
edit('Scripts/Core/RunCoordinator.cs','        private StreetRoute requestedStreetRoute;', '''        private StreetRoute requestedStreetRoute;
        private GenerationResult requestedGeneration;
        public GenerationResult StreetGeneration { get; private set; }''')
edit('Scripts/Core/RunCoordinator.cs','        public void StartStreetRun(int seed, StreetRoute route)', '''        public void StartGeneratedStreetRun(GenerationResult result, StageCatalog catalog)
        {
            if (disposed || Phase != RunPhase.Home) return;
            if (result == null || !result.IsSuccess) throw new ArgumentException("A successful generation result is required.");
            var validation = new LayoutValidator().Validate(result.Layout, catalog);
            if (!validation.IsValid) throw new ArgumentException(string.Join(" | ", validation.Reasons));
            requestedGeneration = result;
            try { StartStreetRun(result.Layout.Seed, StreetGenerationAdapter.ToRoute(result.Layout)); }
            finally { requestedGeneration = null; }
        }
        public void StartStreetRun(int seed, StreetRoute route)''')
edit('Scripts/Core/RunCoordinator.cs','            SegmentIndex = request.IsStreetRun ? 1 : 0;', '            StreetGeneration = request.IsStreetRun ? requestedGeneration : null;\n            SegmentIndex = request.IsStreetRun ? 1 : 0;')
edit('Scripts/UI/FlowScreen.cs','        protected virtual bool ShowStreet => false;', '''        protected virtual bool ShowStreet => false;
        protected virtual void OnViewCreated(Transform panel, Font font) { }
        protected virtual void OnViewRefreshed() { }''')
edit('Scripts/UI/FlowScreen.cs','            status.text = failed', '            OnViewRefreshed();\n            status.text = failed')
edit('Scripts/UI/FlowScreen.cs','            if (this is HomeScreen && Application.CanStreamedLevelBeLoaded(ScenePaths.Stage3StreetSandbox)) CreateStreetButton(panel, font);', '            if (this is HomeScreen && Application.CanStreamedLevelBeLoaded(ScenePaths.Stage3StreetSandbox)) CreateStreetButton(panel, font);\n            OnViewCreated(panel, font);')
edit('Scripts/UI/FlowScreen.cs','rect.anchoredPosition = new Vector2(0, -320);','rect.anchoredPosition = new Vector2(-100, -320);')
edit('Scripts/UI/FlowScreen.cs','rect.sizeDelta = new Vector2(600, 65);','rect.sizeDelta = new Vector2(380, 65);')
edit('Scripts/UI/FlowScreen.cs','"StreetRun · пять сегментов", 24','"StreetRun · seed-прототип", 21')
edit('Scripts/UI/HomeScreen.cs','using Game.Core;', 'using Game.Core;\nusing System;\nusing Game.Street;\nusing UnityEngine.UI;')
edit('Scripts/UI/HomeScreen.cs','        private RunOutcome? outcome;', '''        private RunOutcome? outcome;
        private string streetError = "";
        public InputField SeedInput { get; private set; }
        public string StreetError => streetError;''')
edit('Scripts/UI/HomeScreen.cs','        protected override void ActStreet(RunCoordinator value) => value.StartRun(RunRequest.StreetRun());', '''        protected override void ActStreet(RunCoordinator value)
        {
            streetError = "";
            try
            {
                var data = Resources.Load<StreetCatalogAsset>("StreetCatalog");
                if (data == null) throw new ArgumentException("StreetCatalog resource is missing.");
                var catalog = StreetGenerationAdapter.BuildCatalog(data.Modules);
                if (StreetGenerationAdapter.TryGenerate(SeedInput.text, catalog, out var result, out streetError))
                {
                    Debug.Log("STREET_GENERATED " + result.Diagnostic);
                    value.StartGeneratedStreetRun(result, catalog);
                }
            }
            catch (ArgumentException exception) { streetError = "Ошибка каталога: " + exception.Message; }
            Refresh();
        }
        protected override void OnViewCreated(Transform panel, Font font)
        {
            if (StreetButton == null) return;
            var rect = new GameObject("StreetSeed", typeof(RectTransform), typeof(Image), typeof(InputField)).GetComponent<RectTransform>();
            rect.SetParent(panel, false);
            rect.anchoredPosition = new Vector2(205, -320);
            rect.sizeDelta = new Vector2(190, 65);
            rect.GetComponent<Image>().color = new Color(.12f, .16f, .18f);
            SeedInput = rect.GetComponent<InputField>();
            SeedInput.targetGraphic = rect.GetComponent<Image>();
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(rect, false);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8, 3); textRect.offsetMax = new Vector2(-8, -3);
            text.font = font; text.fontSize = 19; text.color = Color.white; text.alignment = TextAnchor.MiddleLeft;
            SeedInput.textComponent = text;
            var placeholder = Instantiate(text, rect);
            placeholder.name = "Placeholder"; placeholder.text = "Seed · пусто = новый"; placeholder.fontSize = 15; placeholder.color = Color.gray;
            SeedInput.placeholder = placeholder;
        }
        protected override void OnViewRefreshed()
        {
            if (SeedInput != null) SeedInput.gameObject.SetActive(ShowStreet);
        }''')
edit('Scripts/UI/HomeScreen.cs','value.Phase==RunPhase.Home ? "WASD · Space · Q · E"', 'value.Phase==RunPhase.Home ? (string.IsNullOrEmpty(streetError) ? "WASD · Space · Q · E" : streetError)')
edit('Scripts/Sandbox/ArenaController.cs','            OnPhaseChanged();\n        }', '''            if (run.StreetGeneration != null)
            {
                var generated = run.StreetGeneration;
                string fallback = generated.UsedFallback ? " · резерв: " + generated.Diagnostic : "";
                hud.SetHint("Улица 1." + run.SegmentIndex + "/5 · " + run.StreetRoute.ModuleIds[run.SegmentIndex - 1] +
                    " · seed " + generated.Layout.Seed + " · G" + generated.Layout.GeneratorVersion + "/C" + generated.Layout.ContentVersion + fallback);
            }
            OnPhaseChanged();
        }''')
# Fixed-route regression keeps its original purpose while Home now has generated mode.
edit('Tests/PlayMode/StreetRunTests.cs','Assert.That(home.StreetButton,Is.Not.Null);home.StreetButton.onClick.Invoke();home.StreetButton.onClick.Invoke();', 'Assert.That(home.StreetButton,Is.Not.Null);boot.Coordinator.StartRun(RunRequest.StreetRun());boot.Coordinator.StartRun(RunRequest.StreetRun());')
print('Generation runtime integration and seed UI written')
