# CITY — техническая контрольная точка

Дата проверки: 15 декабря 2026. Ветка `release/city-deploy-1`. Базовая опубликованная ревизия `0ec8d7a`. Проверенный код: `1f4cb32` (EVO-05), запись документации — отдельный следующий коммит. Редактор Unity 6000.3.28f1, Windows, пакетный режим. Лицензия редактора восстановлена через Unity Hub; обход лицензирования не применялся.

## 1. Итог автоматических проверок

| Проверка | Результат | Тестов | Длительность | Отчёт |
|---|---|---:|---:|---|
| Полный EditMode | Пройден | 200/200 | 19,3 с | [`checkpoint-edit-02/results.xml`](../TestResults/checkpoint-edit-02/results.xml) |
| Полный PlayMode | Пройден | 203/203 | 484,1 с | [`checkpoint-play-01/results.xml`](../TestResults/checkpoint-play-01/results.xml) |
| Целевой EditMode, фильтр `CityEvolution` | Пройден | 4/4 | 0,08 с | [`checkpoint-target-edit-01/results.xml`](../TestResults/checkpoint-target-edit-01/results.xml) |
| Целевой PlayMode, фильтр `CityEvolution` | Пройден | 2/2 | 3,6 с | [`checkpoint-target-play-01/results.xml`](../TestResults/checkpoint-target-play-01/results.xml) |
| Web-сборка `20261215-112252-9042bc0b` | Успешна | — | 229,3 с | [`build-report.json`](../Builds/CityDeploy/Web/20261215-112252-9042bc0b/build-report.json) |

Ошибок и пропущенных тестов нет. В PlayMode получено 2 458 снимков галереи в [`checkpoint-play-01`](../TestResults/checkpoint-play-01). Предыдущие запуски PlayMode `evo-full-play-01` и `evo-play-02` не имеют `results.xml` и в зачёт не входят.

Web-сборка: 9 506 141 байт, 0 ошибок, 0 ошибок компиляции, 1 предупреждение `CS0414` (`CityEliteArt.vertical` назначен, но не используется). Предупреждение существовало до этой проверки и не исправлялось, чтобы не расширять объём работ.

## 2. Исправление EVO-05

Периодический урон огня и токсина раньше вызывал `ApplyDamage` с `protectionSecondsOverride: 0`. Любой тик заново записывал окно защиты, поэтому прямой удар сразу после тика проходил, а серия тиков могла как расходовать, так и продлевать льготный интервал.

Теперь `CityBurn` вызывает `DamageReceiver.StatusTick(source)`. Новый внутренний путь `Receive(in packet, bool periodic)`:

- сохраняет проверку активности, фазовой неуязвимости и множителей урона;
- не проверяет и не изменяет окно защиты между прямыми ударами;
- не создаёт новый очаг возгорания от тика.

Файлы: `Game/Assets/_Game/Scripts/Actors/DamageReceiver.cs`, `Game/Assets/_Game/Scripts/Actors/CityBurn.cs`.

Проверки:

- `Game.Tests.CityEvolutionTests.ComponentsFollowSettlementAndSurviveDefeat` (EditMode) — награды компонентов после подтверждённого завершения встречи, сохранение при поражении, отсутствие повторного начисления; ожидаемые 10 и 12 компонентов.
- `Game.Tests.WeaponRuntimeTests.CityEvolution_ExchangePreservesCooldownAndReloadConservesAmmo` (EditMode) — обмен сохраняет кулдаун, общий запас патронов и восстановление магазина на всех уровнях.
- `Game.Tests.FixedStreetMapPlayTests.CityEvolution_TicksKeepDirectHitProtection` (PlayMode) — 100 здоровья, 0 брони, окно 10 с; после прямого удара и 1,85 с тиков остаётся 84 здоровья, повторный прямой удар по-прежнему отклонён исходным окном защиты.

## 3. Что реализовано и проверено

| Возможность | Основные файлы | Подтверждение |
|---|---|---|
| 9 семейств × I/II/III-A/III-B, 36 конфигураций, единый расчёт | `Scripts/Combat/CityEvolution.cs`, `WeaponController.cs`, `StreetMap/CityArmory.cs` | `CityEvolutionTests.Matrix`; `CityEvolution_Equipment`; снимки `tier-0-A..B`, `item-0..8` |
| Покупки, ветки, атомарное списание и журнал | `Progression/CityProgressionProfile.cs`, `CityProgressionSession.cs`, `CityProgressionCommands.cs`, `JsonSaveRepository.cs` | `LegacyBalanceAndBranchesSurviveRestart`, `CityProgressionTests`, `ProgressionSaveTests` |
| Компоненты: x-3 и боссы, защита от повторной награды | `StreetMap/Stage5CityAdapter.cs`, `Core/RunCoordinator.cs`, `CityEvolutionProfile.cs` | `ComponentsFollowSettlementAndSurviveDefeat`; 200/200 EditMode |
| Миграция старого профиля и сохранение обеих веток | `CityProgressionProfile.cs`, `JsonSaveRepository.cs` | `LegacyBalanceAndBranchesSurviveRestart`; `ProgressionSaveTests` |
| Мастерская: каталог, фильтр, дерево, подтверждение, сравнение | `UI/CityWorkbench.cs`, `UI/CityShelterRooms.cs` | `CityEvolution_Equipment`; `workshop.png`, `bench.png`, `modules.png` |
| Визуальные детали уровней, руки и эффекты | `UI/CityFigure.cs`, `CityIcons.cs`, `CityHandPose.cs`, `UI/CityFeedback.cs` | `CityArt_Hands`; 36 снимков уровней; `CityArt_MotionInStreetBattle` |
| Три мини-босса в живых встречах | `UI/CityEliteArt.cs`, `AI/CityDistrictEnemy.cs` | `CityArt_EliteLive(0..2)`, `CityArt_MiniBossReview`; `wide-*`, `pose-*`, `study-*` |
| Четыре больших босса: Полицейский, Мясник, Гигант, Затворник | `AI/*Boss*.cs`, `UI/CityEliteArt.cs` | `CityArt_Police`, `CityArt_Frost`, `CityArt_Giant`, `CityArt_Recluse`; `stage-*`, `wide-*` |
| Шесть районных противников | `AI/CityDistrictEnemy.cs` | `CityArt_Districts`; `zone-0..5-*` |
| Анимация оружия, отдача, перезарядка, следы | `UI/CityHandPose.cs`, `Combat/WeaponController.cs` | `CityArt_Hands`, `CityEvolution_Equipment`; `jump-*`, `roll-*`, `motion-*`, `live-*` |
| Периодический урон и защита от дублирования | `Actors/CityBurn.cs`, `Actors/DamageReceiver.cs` | `CityEvolution_TicksKeepDirectHitProtection` |
| Регрессии CITY, убежища, боссов и других режимов | — | Полный EditMode 200/200 и PlayMode 203/203 |
| Web-сборка | `Scripts/Editor/CityWebBuildCommands.cs` | `20261215-112252-9042bc0b`, 0 ошибок |

## 4. Материалы проверки

- Полная свежая галерея: `Game/TestResults/checkpoint-play-01` — 2 458 PNG: районы, интерьеры, 36 конфигураций оружия, анимации, мини-боссы и четыре больших босса, мастерская.
- Сравнение мини-боссов: `Game/TestResults/art04-live2`.
- Большие боссы: `Game/TestResults/art05-v2` (Полицейский), `art06-v1` (Мясник), `art07-v2` (Гигант), `art08-v2` (Затворник).
- Отчёты тестов и сборки перечислены в разделе 1.
- Архив для просмотра: `Game/TestResults/CITY_CHECKPOINT_REVIEW.zip`.

## 5. Остаётся

### Реализовано и проверено

- 36 конфигураций, покупки, переключение открытых веток, совместимость модулей, сохранение кулдауна и боеприпасов.
- Компоненты и миграция профиля, защита от повторных наград.
- Мастерская и сравнение в одном слоте, визуальные уровни оружия.
- Три мини-босса и четыре больших босса в игровых сценах, шесть районных противников.
- Полные наборы EditMode и PlayMode, целевые проверки EVO-05, Web-сборка.

### Реализовано, но не проверено вручную

- Мастерская на реальных мыши, клавиатуре, геймпаде и экранном управлении; узкие экраны и длинные русские подписи; пауза и отсутствие случайной атаки при закрытии.
- Web Player: сохранение профиля, старые профили, прерванный забег, смена сцен; реальный телефон.
- Художественная приёмка деталей уровней, рук, боссов и эффектов; записи боя 1× и 0,5×.
- Баланс на вручную пройденных seed 0, 17, 42: время убийства, расход патронов, полученный урон, смерти.
- Восстановление после прерванного забега в Unity Player и Web.

### Частично реализовано

- EVO-05: автоматические сценарии, полный маршрут в тестах и Web-сборка есть; ручной полный забег базовым оружием и несколько забегов со специализациями не выполнены.
- Галерея статична: видеозаписи 1× и 0,5× отсутствуют.

### Отсутствует

- Заполненный чек-лист ручной приёмки и протокол ручных прохождений.
- Проверки в кабинетах площадок и публикация (вне рамок этой контрольной точки).
- Оружие второй волны (сознательно вне V1).

### Заблокировано

- Технических блокеров нет: лицензия восстановлена, тесты и сборка выполняются. Внешние устройства и кабинеты площадок не предоставлены, поэтому соответствующие пункты считаются непроверенными, а не пройденными.

## 6. Коммиты

- `1f4cb32` — EVO-05: тики статусов не расходуют защиту от прямого удара; тесты и балансовая запись.
- Следующий коммит — эта контрольная точка и обновление прогресса ExecPlan.

## 7. Вывод

Автоматические проверки подтверждают техническую корректность реализованных механик и отсутствие регрессий в существующих наборах. Они не заменяют ручное прохождение, проверку реального ввода, Web/мобильных сохранений, записей боя и художественную приёмку. Готовность CITY 1.0 по этим материалам не заявляется.
