from pathlib import Path
import xml.etree.ElementTree as ET
import subprocess
root=Path(__file__).resolve().parent.parent
first=Path((root/'.agent/S207_RESULTS_PATH.txt').read_text().strip())
final=Path((root/'.agent/S207_FINAL_RESULTS_PATH.txt').read_text().strip())
def stats(path):
 t=ET.parse(path).getroot();cases=t.findall('.//test-case');return (len(cases),int(t.attrib['passed']),int(t.attrib['failed']),int(t.attrib['skipped']),int(t.attrib['inconclusive']))
assert stats(first/'EditMode.xml')==(40,40,0,0,0)
assert stats(final/'PlayMode.xml')==(78,78,0,0,0),stats(final/'PlayMode.xml')
cover=Path((root/'.agent/S207_COVER_RESULTS_PATH.txt').read_text().strip())
assert stats(cover/'PlayMode.xml')==(1,1,0,0,0)
plan=(root/'.agent/S207_PLAN.md').read_text(encoding='utf-8')
plan=plan.replace('- [ ] Исправить','- [x] (2026-11-15) Исправить').replace('- [ ] Добавить отдельный','- [x] (2026-11-15) Добавить отдельный').replace('- [ ] Добавить бочку','- [x] (2026-11-15) Добавить бочку').replace('- [ ] Выполнить новые','- [x] (2026-11-15) Выполнить новые').replace('- [ ] Обновить передачу','- [x] (2026-11-15) Обновить передачу')
plan=plan.replace('CompleteArena(scene,CombatSnapshot)','CompleteArena(scene,Func<CombatSnapshot>)').replace('CompleteArena(string arena, CombatSnapshot state)','CompleteArena(string arena, Func<CombatSnapshot> readState)')
plan=plan.replace('Работа начата.', 'Реализован маршрут с сохранением ресурсов, отдельной боссовой ареной и одним результатом. Полный EditMode40/40 и PlayMode78/78 прошли; первый PlayMode75/78 с тремя ошибками подготовки тестов сохранён.')
plan+='''

Обновление после проверки, 15 ноября: CompleteArena принимает функцию чтения снимка и вызывает её в LateUpdate до выключения боя. Это учитывает последнее попадание в кадре выхода. Первый PlayMode total78:75 passed/3 failed. В новых тестах отключённый AI не публиковал Died, а установка Rigidbody.position ещё не обновила Transform, используемый взрывом. Подготовка исправлена без ослабления assertions. Полный повтор78/78, старые Foundation неизменны. Точные XML и команды — в передаче S2_07_HANDOFF. Ручная приёмка нового маршрута остаётся открытой.
'''
(root/'Game/Docs/Plans/S2_07_ROUTE_PLAN.md').write_text(plan,encoding='utf-8')
handoff=f'''# S2-07 — арена с бочкой → полицейский → результат

15 ноября 2026. База `6a73363`, ветка `feat/stage2-arenas`. Исполнитель — У2, после реализации У1-части по согласованию пользователя. Прочитаны S2_05_HANDOFF и S2_06_HANDOFF, API сверены с кодом. Пользователь принял смешанную арену и бочку; новый маршрут и последняя корректировка F6 ещё требуют ручного просмотра. Независимое ревью У1 не подменяется этим отчётом.

## Что доступно

Открыть `Assets/_Game/Scenes/Bootstrap.unity`, Play. В Home прежняя основная кнопка запускает Stage 1, новая вторая — «Stage 2: арена и полицейский». Новый профиль: Home → Stage2CombatSandbox → Stage2BossSandbox → результат в Home → «В убежище». На первой арене три обязательных разных врага; после их уникальных смертей открывается зелёный выход, E работает только в радиусе1.5. Первая зачистка не публикует Victory. После смерти босса — автоматический Victory; смерть героя/отказ завершают попытку раньше. Смерть имеет приоритет в одном кадре с выходом/смертью босса. В результате награды не начисляются.

Бочка добавлена экземпляром принятого prefab в(-5,-6); взрыв не входит в registry/обязательную зачистку. Прежние cover A/B и стены сохранены. Бочка damage50/radius3.5/push3/stun2 по прежнему API, блокирование World, не прямое обнуление брони. Попасть можно настоящей пулей/ножом, подойдя/выстроив линию огня; autoaim выбирает врагов, бочка не цель реестра.

Stage2BossSandbox — новая копия геометрии отдельной PoliceBossPreview с обычным ArenaController, одним PoliceBoss, тем же HUD, вводом и одним EventSystem/InputSystemUIInputModule. Диагностический HazardBossPreview отсутствует, F6 не наносит урон в маршруте. Выход скрыт, победа по смерти босса, миньоны не отдельные обязательные цели. Configure босса/бочки сохранены в исходных prefab, ничего не заменено; на сцене вызывается PoliceBoss.Initialize(registry,hero.transform), один registry и AutoAimSelector.Configure(registry).

В отдельной PoliceBossPreview F6 теперь снимает MaxHealth/3, то есть600→400(стадия2)→200(стадия3)→0(смерть). Было150, оттого первое нажатие не меняло стадию. Реальные пороги400/200 не менялись. Следующий цикл атаки использует новую стадию; уже начатая атака заканчивается по прежнему режиму. Призыв2 один раз при первом кувырке стадии2, затем4 один раз после первого кувырка стадии3, живые предыдущие остаются, максимум6. Темп пуль15/.1защита и скорость героя5.5 сохранены.

## Core и перенос состояния

RunRequest.Stage2(seed), IsStage2Route и ScenePaths.Stage2BossSandbox — добавления к старым Sandbox/Stage2Diagnostic. Последний остаётся одноаренным диагностическим API, но Home запускает новый Stage2. RunCoordinator.ActiveArena хранит текущую арену. CompleteArena(string,Func<CombatSnapshot>) запоминает запрос первой арены и читает актуальный снимок в ResolvePendingFinish/LateUpdate. Повторный/устаревший источник игнорируется. Любой принятый конечный исход отменяет промежуточный переход; среди исходов Defeat выше Victory выше Abandoned. RunId один на обе сцены, LastOutcome остаётся null до фактического завершения.

PlayerTransfer — nullable CombatSnapshot только в памяти. На новой сцене PlayerCombatFacade.RestoreForEncounter восстанавливает HP, броню, магазин, резерв, выносливость и выбранный пистолет/нож до управления/HUD. Никакого лечения или пополнения. Методы восстановления валидируют диапазоны; DamageReceiver не восстанавливает погибшего/уже повреждённого героя. Перезарядка/таймеры атак/оглушение/защита после попадания не переносятся: это краткие состояния прошлой сцены. Новая попытка сбрасывает снимок и создаёт свежие ресурсы/объекты. Contracts/CombatContracts.cs v0.1 не изменён, постоянного хранения нет.

При LoadingArena/ReturningHome контроллер выключает AI и управление, очищает held-ввод и все ProjectilePool своей сцены через новый ClearActive (тот же Despawn, который использовал OnDisable). Собственные пули/миньоны босса дополнительно очищает его штатный lifecycle. Подписки снимаются в DetachCombat; разгрузка не убийство. Пауза замораживает scaled timers, отказ/смена сцены/новый старт возвращают Time.timeScale=1. После смерти Resume не разрешает бой.

## Фактическая проверка

Windows Unity Editor6000.3.28f1. Создание через Game.Editor.Stage2RouteScenes.Apply успешно, маркер S207_ROUTE_SCENES_READY и штатный return0 в create.log. EditorBuildSettings содержит Bootstrap/Home/CombatSandbox/Stage2CombatSandbox/Stage2BossSandbox; диагностические preview не включены. BuildStage1Windows/Android исходники не изменены и используют только свои три сцены. Отдельных Stage2 сборок в S2-07 не делали: это S2-08.

EditMode discovered/executed/passed=40/40/40, failed/skipped/inconclusive=0, exit0. XML `{(first/'EditMode.xml').relative_to(root).as_posix()}`.

Полный PlayMode discovered/executed/passed=78/78/78, failed/skipped/inconclusive=0, exit0. XML `{(final/'PlayMode.xml').relative_to(root).as_posix()}`. Логи рядом. Первый PlayMode78:75 passed/3 failed, exit2, XML `{(first/'PlayMode.xml').relative_to(root).as_posix()}` сохранён. Ошибки были в подготовке новых сценариев: отключённый AI не публиковал Died и Rigidbody.position не успевала отражаться в Transform. Перед боевым убийством тест возвращает подписки AI; при телепортации задаёт согласованные transform/body позиции. Assertions урона/блокирования/счётчика не ослаблены.

Новые Core-сценарии: единая последовательность/RunId, отсутствие результата перед боссом, дубли, позднее попадание, Defeat/Abandoned в кадре выхода, мёртвый снимок, отказ загрузки/повтор, F6 ровно треть. Новые PlayMode стартуют из Bootstrap и настоящей кнопки Home: сохранение ресурсов, проверка очистки активных пулов непосредственно на LoadingArena до выгрузки; реальный взрыв бочки с потерей брони/HP, толчком/оглушением и паузой без включения в3 врага; реальное укрытие блокирует взрыв; Defeat на промежуточном выходе; все3 стадии босса/2+4 призыва/пауза подготовки/смерть во время подготовки; стены останавливают босса и толчок героя; десять маршрутов с Victory/Defeat/Abandoned, двойными нажатиями, свежими объектами/RunId, отсутствием активных пуль/миньонов и timeScale1. Это автоматические Editor-сценарии, не ручное прохождение standalone.

Старые FoundationFlowTests и RunCoordinatorTests не менялись. В Stage2ArenaTests изменены только места запуска: вместо Home secondary (теперь новый маршрут) явно вызывается прежний RunRequest.Stage2Diagnostic. Все прежние assertions диагностического профиля сохранены; новый Home secondary проверяет отдельный набор Stage2RouteIntegrationTests.

Команды из корня: Unity.exe -batchmode -quit -projectPath <root>/Game -executeMethod Game.Editor.Stage2RouteScenes.Apply -logFile <results>/create.log; затем отдельные -batchmode -projectPath <root>/Game -runTests -testPlatform EditMode либо PlayMode -testResults <new-results>/<platform>.xml -logFile <new-results>/<platform>.log. Для тестов -quit не добавлять, процесс запускать с ожиданием завершения и получать настоящий ExitCode. Первый прямой GUI-запуск создания вернул управление до окончания; успех подтверждён финалом create.log, не ранним $LASTEXITCODE.

## Ограничения и следующий шаг

Ручная приёмка нового Bootstrap-маршрута открыта. Проверить первичную арену/бочку, перенос истощённых ресурсов, босса, паузу, смерть и повтор. Тяжесть босса с ограниченным боезапасом требует оценки: пополнения/награды не добавлялись, нож доступен. Старый диагностический профиль теперь также видит бочку в общей Stage2CombatSandbox; его одноаренное завершение сохранено.

Android-телефон, Mac, standalone Stage2/производительность, разные реальные Safe Area и независимое ревью У1 не проверены. Геометрический арт/прямолинейный AI и всенаправленная броня щитов остаются прототипными; навигация не внедрялась. Пять сегментов, генератор, торговля, добыча/награды и сохранения не добавлены. S2-08 — отдельные сборки/платформенная приёмка и замеры после ручного подтверждения маршрута. Stage 2 целиком завершённым не объявляется.

ExecPlan `Game/Docs/Plans/S2_07_ROUTE_PLAN.md`. Явный список фиксации `.agent/S207_COMMIT_PATHS.txt`; результаты/Library/scratch не входят. Локальный коммит после diff, push/merge не поручены.
'''
handoff+=f'\nДополнительно после полного набора уточнена геометрия одного теста укрытия: бочка(-10.5,-3), герой(-7.5,-3), оба снаружи по разные стороны CoverA. Только этот изменённый сценарий повторно выполнен: discovered/executed/passed1/1/1, failed/skipped/inconclusive0, exit0, XML `{(cover/"PlayMode.xml").relative_to(root).as_posix()}`. Это повтор одного из78 случаев, а не79 различных тестов.\n'
(root/'Game/Docs/S2_07_HANDOFF.md').write_text(handoff,encoding='utf-8')
p=root/'Coordination/ROLE_2_STATUS.md'
p.write_text('''# S2-07 — актуально 15 ноября 2026

Реализован новый профиль Bootstrap/Home → Stage2CombatSandbox с бочкой → Stage2BossSandbox → читаемый результат → Home. Три уникальные смерти и E в зоне ведут к боссу без итога; смерть босса завершает попытку. RunId один, HP/броня/патроны/выносливость/выбор оружия переносятся без пополнения. Один registry, HUD/ввод/пауза прежние. Defeat имеет приоритет, пулы очищаются до перехода, подписки/миньоны не остаются. Stage1/Core Foundation assertions/v0.1 и принятые prefab сохранены. F6 только в preview теперь снимает200HP из600 и переводит на стадии2/3 первым/вторым нажатием.

Windows Editor EditMode40/40, PlayMode78/78, failed/skipped/inconclusive0, exit0. Десять автоматических маршрутов и новые сценарии взрыва/переноса/босса/смерти/паузы проходят. Первый PlayMode75/78 с ошибками подготовки тестов сохранён и описан в Game/Docs/S2_07_HANDOFF.md вместе с XML/API. В прежних Stage2ArenaTests изменён только явный запуск диагностического запроса, поскольку Home secondary теперь запускает новый полный маршрут.

Пользователь ранее принял смешанный бой и бочку. Новый маршрут ещё на ручной приёмке; Android/Mac/standalone/производительность и независимое ревью У1 открыты. Следующий ограниченный шаг S2-08 — отдельные Stage2 сборки, настоящие циклы и замеры после ручной проверки. Пять сегментов/генератор/награды/сохранения не добавлялись. Локальный коммит явных путей, без push/merge. Ниже исторические статусы.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
p=root/'Game/Docs/S2_06_HANDOFF.md'
p.write_text('''# Дополнение S2-07 — F6 и интеграция

15 ноября: только в отдельной PoliceBossPreview диагностический шаг изменён150→MaxHealth/3=200. Первое F6600→400 включает стадию2, второе400→200 включает3, третье убивает. Реальные пороги400/200 были верны и не менялись. Уже начатая атака заканчивается прежним режимом. В основном Bootstrap-маршруте отладочной F6 нет. Полная интеграция/API/новые XML — S2_07_HANDOFF.md. Ниже передача с историческим описанием150.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
# Only normalize serialization whitespace introduced by our Unity creation.
owned=['Game/Assets/_Game/Scenes/Stage2CombatSandbox.unity','Game/Assets/_Game/Scenes/Stage2BossSandbox.unity']
owned += [str(p.relative_to(root)).replace('\\','/') for p in (root/'Game/Assets/_Game').rglob('*.meta') if p.as_posix().endswith(('Stage2BossSandbox.unity.meta','Stage2RouteScenes.cs.meta','Stage2RouteTests.cs.meta','Stage2RouteIntegrationTests.cs.meta'))]
for name in owned:
 p=root/name;p.write_text('\n'.join(line.rstrip() for line in p.read_text(encoding='utf-8-sig').splitlines())+'\n',encoding='utf-8')
paths=subprocess.check_output(['git','diff','--name-only'],cwd=root,text=True).splitlines()
# Do not include any transient Unity test-runner settings.
paths=[p for p in paths if p!='Game/ProjectSettings/ProjectSettings.asset']
paths += ['Game/Docs/Plans/S2_07_ROUTE_PLAN.md','Game/Docs/S2_07_HANDOFF.md','Game/Assets/_Game/Scenes/Stage2BossSandbox.unity','Game/Assets/_Game/Scenes/Stage2BossSandbox.unity.meta','Game/Assets/_Game/Scripts/Editor/Stage2RouteScenes.cs','Game/Assets/_Game/Scripts/Editor/Stage2RouteScenes.cs.meta','Game/Assets/_Game/Tests/EditMode/Flow/Stage2RouteTests.cs','Game/Assets/_Game/Tests/EditMode/Flow/Stage2RouteTests.cs.meta','Game/Assets/_Game/Tests/PlayMode/Stage2RouteIntegrationTests.cs','Game/Assets/_Game/Tests/PlayMode/Stage2RouteIntegrationTests.cs.meta','.agent/S207_COMMIT_PATHS.txt']
paths=sorted(set(paths))
(root/'.agent/S207_COMMIT_PATHS.txt').write_text('\n'.join(paths)+'\n',encoding='utf-8')
print('Wrote final documents and explicit manifest:',len(paths),'paths')
