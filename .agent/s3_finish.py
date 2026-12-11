from pathlib import Path
import json,subprocess,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
results=Path((root/'.agent/S3_FINAL_RESULTS_PATH.txt').read_text().strip())
counts={}
for mode in ['EditMode','PlayMode']:
 t=ET.parse(results/(mode+'.xml')).getroot();cases=t.findall('.//test-case')
 assert cases and all(c.get('result')=='Passed' for c in cases),t.attrib
 assert t.get('failed')=='0' and t.get('skipped')=='0' and t.get('inconclusive')=='0',t.attrib
 assert len({c.get('fullname') for c in cases})==len(cases)
 counts[mode]=len(cases)
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md';s=p.read_text(encoding='utf-8')
for phrase in ['Добавить границу','Создать6','Проверить пять','Оформить S3_04']:
 s=s.replace('- [ ] '+phrase,'- [x] (2026-11-16) '+phrase)
s=s.replace('Работа начата.',f'Реализованы профиль и каталог, полные EditMode{counts["EditMode"]}/{counts["EditMode"]} и PlayMode{counts["PlayMode"]}/{counts["PlayMode"]} прошли. Ручное прохождение остаётся открытым.')
s+='\nОбновление16 ноября. Первая компиляция обнаружила ошибочный OpenSceneMode вместо NewSceneMode в новом редакторском helper, исправлено до создания ресурсов. Первичный лог сохранён в s3-runtime-4ff0d35e85504a12b54eaf010280774c. Новая сцена и6 модулей созданы Unity, экспортированы данные сетки. Граница StartStreetRun(seed,StreetRoute) принята для будущего адаптера RunLayout. Подтверждены пять перезагрузок, сохранение ресурсов, промежуточный пустой исход и приоритет смерти. Проверка соответствия World включает4320 клеток и24 начальных кандидата призыва босса. Ручной баланс/сборки/устройства остаются открытыми.\n'
p.write_text(s,encoding='utf-8')
report=f'''# S3-02 / S3-04A — StreetRun и каталог модулей

16 ноября2026, У2. База cc67773, ветка feat/stage3-runtime. Проверены правила и обе личные последовательности Stage3, передачи S2-08. Изменения У1 Generation отсутствуют в данной работе. Локальные черновики сохранены. ExecPlan Game/Docs/Plans/S3_RUNTIME_PLAN.md.

## Как увидеть результат

Открыть Assets/_Game/Scenes/Bootstrap.unity и нажать Play. В Home третья кнопка «StreetRun · пять сегментов» запускает фиксированные street_a,street_b,street_c,street_a,street_boss. WASD/стрелки — движение, Space — атака, Q — оружие, E/экранная кнопка — дверь после зачистки. Обычные сегменты имеют3 врагов, пятый — полицейского. Первые4 двери переводят к следующему модулю, смерть босса завершает попытку. В HUD видны1.N/5 и Id. Пауза/выход домой прежние. Stage3StreetSandbox требует запуска через Bootstrap, отдельный прямой Play не является входом профиля.

Одна новая сцена загружает новый экземпляр выбранного prefab через StreetSceneLoader.Awake до ArenaController.Bind. Один RunCoordinator сохраняет RunId, SegmentIndex и CombatSnapshot. HP/броня/магазин/резерв/выносливость/выбор оружия переносятся. Краткие состояния перезарядки/защиты/оглушения заканчиваются при переходе по прежнему правилу. CompleteArena принимает индекс и игнорирует запрос старого сегмента, повторный запрос и конечный исход разрешаются в LateUpdate. Босс и бочка используют принятые prefab/API. Снимок восстанавливается до включения управления. Очищаются пулы и подписки старой сцены.

## Граница будущего RunLayout

Game.Street.StreetRoute(IReadOnlyList<string> ids) копирует5 Id и предоставляет read-only ModuleIds. В v1 первые4 допускают street_a/b/c, последний street_boss. Game.Core.RunCoordinator.StartStreetRun(int seed,StreetRoute route) — единственный вход будущего адаптера RunLayout в Core. У1/У2 после передачи S3-01/03 сопоставят SegmentLayout.ModuleId с этой коллекцией. Генератор и типы Game.Generation здесь не создавались. RunRequest.StreetRun(seed) сейчас использует StreetRoute.Fixed(). UI seed и случайность — последующий S3-06.

## Данные У1 и геометрия

Машиночитаемый экспорт Game/Docs/S3_STREET_CATALOG.json, contentVersion1, modules6. Каждый элемент содержит id/kind/width/height/origin/cellSize/actorClearance/walkable/entry/exit/spawnCells. Координаты клеток целочисленные, индекс y*width+x, центр origin+(cell+.5)*cellSize. Все размеры36×20, origin(-18,-10), шаг1, actorClearance.45. Walkable получен Physics2D.OverlapCircle по слою World, это свободный центр актора с запасом относительно героя/обычных врагов. Entry/Exit — клетки(3,3)/(32,3), в мире(-14.5,-6.5)/(14.5,-6.5).

Исходники Unity-данных Game.Street.StreetModuleDefinition и StreetModule, каталог assets в Assets/_Game/Data/Stages/Street/, соответствующие prefab в Assets/_Game/Prefabs/Rooms/Street/. При изменении геометрии данные необходимо повторно пересчитать и сверить с экспортом. Сохранённый JSON является передачей для независимой проверки, адаптер к окончательным конструкторам У1 добавляется после S3-01.

street_entry (Entry) и street_rest (Rest) — безопасные отдельные модули вне обязательной пятёрки. street_a/b/c (Combat) имеют одного ближнего, прыгуна и стрелка в мире(-9.5,-6.5),(-1.5,-2.5),(10.5,-4.5), клетки(8,3),(16,7),(28,5). В a бетонная преграда(-10,6), размер4×3. В b преграда(0,6),6×2 и бочка(-5.5,-6.5). В c две преграды(-11,6)/(11,6),3×2. Бетон — крупные непростреливаемые World-блоки. Нижняя улица открыта для прямолинейного AI, игрок может подойти к каждому врагу. Видимые стены x±18/y±10 имеют толщину.5. Safe Area HUD и боевые контролы берутся из существующей оболочки.

street_boss (Boss) — открытая площадка с полицейским(3.5,1.5), клетка(21,11). Его collider radius2 проверен отдельно от player-сетки. Все24 начальных кандидата призыва на радиусах3/4.5 проверены на World с радиусом.45. Размещение во время кувырка по-прежнему проверяет штатный PoliceBoss.SpawnMinions, при полностью закрытом месте возможен меньший призыв. Произвольная смена геометрии требует новой проверки. Обход преград AI остаётся прямолинейным, узкие лабиринты в эти модули не добавлены.

## Фактические проверки

Windows Unity6000.3.28f1. Создание через Game.Editor.Stage3Assets.Create успешно, create.log exit0. Первый create дал compile error CS1503, OpenSceneMode заменён на NewSceneMode, первичный лог сохранён. Ресурсы созданы разрешённым Unity с новыми meta, исходные сцены и prefab предыдущих профилей не пересоздавались.

EditMode discovered/executed/passed={counts['EditMode']}/{counts['EditMode']}/{counts['EditMode']}, PlayMode={counts['PlayMode']}/{counts['PlayMode']}/{counts['PlayMode']}. Failed/skipped/inconclusive0 в обоих, process exit0. XML/логи в {results.relative_to(root).as_posix()}/. Это полные наборы, прежние Foundation assertions сохранены.

StreetModuleTests проверяет read-only копию маршрута/отказ неверным Id,5 сегментов/дубли/устаревший индекс/Defeat,4320 клеток всех6 модулей сравнением с реальной физикой, BFS от входа ко всем спавнам/выходу, начальную геометрию босса и24 кандидата. StreetRunTests начинает через Bootstrap/Home, автоматически проходит5 сегментов с ожидаемыми Id, свежими героями, одним registry, сохранёнными HP80/броня0/магазин3/резерв7, паузой, результатом только в конце, свежим повтором и Defeat на первом выходе. Боевые цели в тестах уничтожаются пакетами урона, это проверка интеграции, не ручной бой пользователя.

## Открытые условия

Ручной игровой проход и баланс5 сегментов ещё открыты. Боезапас прежний8+16 на весь маршрут, нож доступен, автоматического пополнения нет. Нужна оценка сложности и застреваний конкретным игроком. S3-04B расширит проверки переходов/смерти/ввода, S3-06 подключит генератор, S3-08 — отдельные сборки/устройства. Физическая сетка проверяет достижимость игроком, не заменяет навигацию AI. Платформенные условия и ограничения инструментов S2-08 остаются открытыми. Stage3 целиком завершённой не объявляется.

## Следующий шаг У1

Использовать JSON шести модулей для валидатора и1000 seed после согласования S3-01. Проверить известные Id, четыре Combat и один Boss, повтор street_a, fallback a,b,c,a,boss, координаты сетки. При замечаниях прислать Id/клетку/причину. Контракт конструктора Game.Generation и его файлы принадлежат У1. Передача этой работы требует отдельного действующего поручения на push/merge, сейчас предусмотрен локальный коммит явных путей.
'''
(root/'Game/Docs/S3_04_MODULES_HANDOFF.md').write_text(report,encoding='utf-8')
p=root/'Coordination/ROLE_2_STATUS.md'
p.write_text(f'''# S3-02 / S3-04A — 16 ноября2026

Ветка feat/stage3-runtime от cc67773. Добавлены StreetRun в существующий Core и Bootstrap/Home, фиксированная пятёрка a,b,c,a,boss, новая Stage3StreetSandbox и6 отдельных prefab/asset модулей. Перенос ресурсов и промежуточные переходы работают, один RunId и индекс. Граница У1 — StartStreetRun(seed,StreetRoute), передача данных Game/Docs/S3_STREET_CATALOG.json. Namespace Generation не занят. ExecPlan S3_RUNTIME_PLAN.md, передача S3_04_MODULES_HANDOFF.md.

Windows Editor полные EditMode{counts['EditMode']}/{counts['EditMode']} и PlayMode{counts['PlayMode']}/{counts['PlayMode']}, failed/skipped/inconclusive0, exit0. Проверены физическая сетка6 модулей, BFS, площадка босса/кандидаты призыва, пять переходов, ресурсы, исход и повтор. Первичная compile error редакторского helper исправлена, лог сохранён. Ручной проход/баланс, генератор У1, расширенная S3-04B и Players/Android/замеры остаются открытыми. Следующая задача — ручной просмотр и S3-04B. Локальная фиксация собственных путей, без отправки. Ниже история.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
# Trim only new Unity-authored assets before checking the explicit diff.
tracked=subprocess.check_output(['git','diff','--name-only'],cwd=root,text=True).splitlines()
untracked=subprocess.check_output(['git','ls-files','--others','--exclude-standard'],cwd=root,text=True).splitlines()
paths=list(tracked)
prefixes=['Game/Assets/_Game/Scripts/Street','Game/Assets/_Game/Prefabs/Rooms','Game/Assets/_Game/Data/Stages']
extras=['Game/Assets/_Game/Scenes/Stage3StreetSandbox.unity','Game/Assets/_Game/Scenes/Stage3StreetSandbox.unity.meta','Game/Assets/_Game/Scripts/Editor/Stage3Assets.cs','Game/Assets/_Game/Scripts/Editor/Stage3Assets.cs.meta','Game/Assets/_Game/Tests/EditMode/StreetModuleTests.cs','Game/Assets/_Game/Tests/EditMode/StreetModuleTests.cs.meta','Game/Assets/_Game/Tests/PlayMode/StreetRunTests.cs','Game/Assets/_Game/Tests/PlayMode/StreetRunTests.cs.meta','Game/Docs/Plans/S3_RUNTIME_PLAN.md','Game/Docs/S3_04_MODULES_HANDOFF.md','Game/Docs/S3_STREET_CATALOG.json','.agent/START_STAGE_3_ROLE_1.md','.agent/START_STAGE_3_ROLE_2.md']
paths += [p for p in untracked if p in extras or any(p.startswith(prefix) for prefix in prefixes)]
paths=[p for p in paths if p!='Game/ProjectSettings/ProjectSettings.asset']
for path in paths:
 if path.endswith(('.prefab','.asset','.unity','.meta')) and path!='Game/ProjectSettings/EditorBuildSettings.asset':
  p=root/path;p.write_text('\n'.join(line.rstrip() for line in p.read_text(encoding='utf-8-sig').splitlines())+'\n',encoding='utf-8')
paths.append('.agent/S3_RUNTIME_COMMIT_PATHS.txt')
(root/'.agent/S3_RUNTIME_COMMIT_PATHS.txt').write_text('\n'.join(sorted(set(paths)))+'\n',encoding='utf-8')
print('Final evidence and manifest written',counts)
