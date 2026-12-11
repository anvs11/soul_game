# StreetRun — фиксированная улица и модульный каталог

Этот ExecPlan поддерживается по `.agent/PLANS.md`. База cc67773, ветка feat/stage3-runtime, 16 ноября2026. Задачи S3-02 и S3-04A.

## Purpose / Big Picture

Игрок из Bootstrap/Home выбирает StreetRun и проходит a,b,c,a,boss одной попыткой. У1 получает шесть отдельных модулей с данными проходимости для независимой разработки генератора. Реальные Unity-коллайдеры определяют сетку. Новая сцена Stage3StreetSandbox загружает выбранный модуль, прежний ArenaController подключает бой и HUD.

## Progress

- [x] (2026-11-16) Прочитаны правила, личные планы и передачи S2-08, сверена база, создана ветка.
- [ ] Добавить границу StreetRoute и профиль в существующий координатор.
- [ ] Создать6 модулей/prefab/данные через Unity и сцену загрузки.
- [ ] Проверить пять переходов, исходы и соответствие сетки физике.
- [ ] Оформить S3_04_MODULES_HANDOFF, свой статус и локальную фиксацию.
- [ ] Ручная приёмка пользователя, устройства/сборки последующих шагов.

## Surprises & Discoveries

Исходный ArenaController допускает3 врагов либо1 босса. Его можно переиспользовать, если новый загрузчик сначала создаёт модуль и ConfigureMixed до SceneFlow.Bind. Повторно загружаемая сцена имеет одно имя, поэтому промежуточный запрос должен также учитывать индекс сегмента.

## Decision Log

16 ноября, Codex. Один StreetRoute хранит неизменяемую копию5 строк Id и проверяет форму Combat×4/Boss. Поздний адаптер У1 преобразует RunLayout в этот единственный вход. Namespace Game.Generation принадлежит У1. Новый профиль получает отдельную третью кнопку Home.

16 ноября, Codex. Чтобы уже работал фиксированный маршрут, минимальная часть переходов будущего S3-04B выполняется сейчас. Используем прежний перенос CombatSnapshot и LateUpdate приоритет смерти, новый экземпляр героя на сегмент. Вспомогательные entry/rest сохраняются в каталоге вне5 обязательных встреч. Модули имеют единый размер36×20, открытый нижний путь, укрытия вынесены к верхней границе для нынешнего AI. Боссовая площадка открытая.

## Outcomes & Retrospective

Работа начата. Полная приёмка Stage3, случайный маршрут, экономика и платформенные сборки выполняются следующими задачами. Итог дополнить фактическими XML и ограничениями.

## Context and Orientation

Корень C:/Users/user/projects/soul_game, Unity-проект Game. Scripts/Core/RunCoordinator.cs владеет попыткой, SceneFlow загружает сцену и связывает FlowScreen. Sandbox/ArenaController.cs уже умеет бой3 врагов/босса, паузу, HUD и очистку пулов. Scripts/Street/ получит StreetRoute, StreetModule, StreetModuleDefinition, StreetSceneLoader. Assets/_Game/Prefabs/Rooms/Street хранит новые prefab, Data/Stages/Street — каталог из6 asset. Исходные боевые prefab используются экземплярами. Применяются реальные API ConfigureMixed, AutoAimSelector.Configure и Initialize(registry,hero).

## Plan of Work

Сначала расширить RunTypes/RunCoordinator новым профилем и индексом, добавить в CompleteArena optional segmentIndex для проверки запоздалого запроса. На загрузке того же Stage3StreetSandbox индекс увеличивается, снимок переносится, результат остаётся пустым до босса. У ArenaController восстановить снимок для любого Street-сегмента и направить выход через CompleteArena с индексом.

Затем добавить третью кнопку FlowScreen/Home, loader, новые данные модулей. Редактор Stage3Assets создаёт новый prefab для каждого Id с World стенами, визуальным полом, входом/выходом и точками3 противников либо босса. Бочка только в street_b. После временной активации World-геометрии Physics2D.OverlapCircle вычисляет свободные клетки для радиуса.45, отдельно проверяется радиус2 босса. Сетка36×20 с шагом1, центр клетки origin+(x+.5,y+.5). Bake игнорирует акторов, проверяет World. BFS по4 соседям проверяет обязательные клетки. Создать новую сцену копированием общей оболочки и удалением только лишнего контента в новой копии. Скрипт повторного создания при совпадении путей отказывается перезаписывать ресурсы.

## Concrete Steps

Из корня выполнить разрешённый Unity6000.3.28f1 с -batchmode -quit -projectPath <root>/Game -executeMethod Game.Editor.Stage3Assets.Create -logFile <new-results>/create.log. Затем отдельные -batchmode -projectPath <root>/Game -runTests -testPlatform EditMode либо PlayMode -testResults <new-results>/<mode>.xml -logFile <new-results>/<mode>.log. Для Runner -quit отсутствует. Все результаты в новой папке Game/TestResults/s3-runtime-<guid>. Unity закрывается перед batch, исходники не меняются во время тестирования.

## Validation and Acceptance

Новые EditMode проверки маршрута, неверного набора/индекса/позднего запроса, исхода в том же кадре и невалидных Id. PlayMode проходит из Bootstrap через настоящую третью кнопку, подтверждает5 разных экземпляров, ожидаемые Id, реальное число врагов, отсутствие промежуточного результата и перенос ресурсов, паузу/повтор/Defeat. Отдельная проверка создаёт каждый prefab, сравнивает все клетки с физикой World и проверяет BFS ко всем входам/выходам/спавнам. Боссовый collider и кандидаты призыва проверяются на свободной площадке. Сохранить прежние Foundation assertions. Ручной просмотр — Bootstrap, StreetRun, обычный бой, E у зелёной двери, итог после босса.

## Idempotence and Recovery

Новые пути проверяются до создания, существующие prefab/сцены сохраняются. Не удалять черновики/результаты, не использовать reset/clean. При ошибке сохранить лог и выполнить исправление в новой папке результатов. Git-коммит только явных путей после diff, отправка сейчас не поручена.

## Artifacts and Notes

Передача Game/Docs/S3_04_MODULES_HANDOFF.md описывает геометрию, клетки/экспорт JSON, API, файлы, XML и ручные ограничения. Координатор и UI — собственность У2. У1 получает данные без зависимости от новой сцены и без чужих изменений Generation.

## Interfaces and Dependencies

StreetRoute(IReadOnlyList<string> ids), StreetRoute.Fixed(), ModuleIds только для чтения, Count5. RunRequest.StreetRun(seed), IsStreetRun. RunCoordinator.StreetRoute/SegmentIndex/StartStreetRun(seed,route). Это единственная будущая граница RunLayout. StreetModuleDefinition содержит Id, Kind, Prefab, GridOrigin, Width/Height, Walkable, Entry/Exit/SpawnCells, ActorClearance. Данные описывают конкретную Unity-компоновку, будущий адаптер У1 получает plain data через JSON с6 описаниями. Существующий DamagePacket, боевой контракт и Player.inputactions используются напрямую.

Первичная редакция фиксирует минимальную рабочую пятёрку и самостоятельный каталог до передачи генератора У1.
