from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
results=Path((root/'.agent/S304B_RESULTS.txt').read_text().strip())
final=Path((root/'.agent/S304B_FINAL_RESULTS.txt').read_text().strip())
counts={}
for mode in ['EditMode','PlayMode']:
 folder=results if mode=='EditMode' else final
 t=ET.parse(folder/(mode+'.xml')).getroot();cases=t.findall('.//test-case')
 assert cases and all(c.get('result')=='Passed' for c in cases),t.attrib
 assert t.get('failed')=='0' and t.get('skipped')=='0' and t.get('inconclusive')=='0',t.attrib
 assert len({c.get('fullname') for c in cases})==len(cases)
 counts[mode]=len(cases)
report=f'''# S3-04B — переходы, обнаружение и портал

16 ноября2026, роль2. База0ec3cf4, feat/stage3-runtime. Пользователь проверил ранний StreetRun и запросил большее обнаружение, скрытый до зачистки ближний выход и новое направление структуры игры. Новая стратегия сохранена в STREET_MAP_AND_BOSS_STRATEGY.md и отмечена в обоих личных планах. Полноценная фиксированная многокомнатная карта и новые мини-боссы относятся к следующей интеграции. Здесь проверена текущая цепочка4 площадки+полицейский.

## Наблюдаемое поведение

Bootstrap → Home → StreetRun. У обычных врагов StreetRun обнаружение10.5, потеря14, память2 scaled seconds. World закрывает луч видимости. Настройки применяются к экземплярам EnemyPerception загрузчиком до Initialize. Исходные боевые prefab и другие профили сохраняют прежние настройки. На сцене один registry и настоящий HUD/ввод.

На обычной площадке3 обязательные цели, разгрузка не убийство, бочка вне счётчика. Выход имеет скрытый маркер до всех уникальных смертей. StreetExitPortal создаёт видимое голубое кольцо один раз после зачистки и размещает его на радиусе2.5 либо3.5 от героя. Кандидат требует круг.65 без World/живых DamageReceiver, открытый луч от героя и принадлежность модулю. Если16 локальных кандидатов закрыты, проверяются центры клеток модуля с выбором ближайшего подходящего. При отсутствии свободного места портал остаётся закрыт, ошибочный переход не принимается. В нынешних открытых модулях локальное размещение у стены проверено. Повторное TryOpen сохраняет позицию. Interact действует в радиусе1.5, до открытия и на паузе не работает. Полицейский по-прежнему завершает текущую тестовую попытку смертью.

HUD StreetRun показывает условие зачистки и сообщение о портале. Подсчёт живых врагов остаётся внутренним условием. Маркер-конфигуратор внутри prefab существует как точка данных, видимый выход появляется только при зачистке. Красного квадрата на старте нового профиля нет. Материал кольца освобождается при уничтожении, повтор даёт свежий экземпляр.

## Состояния попытки

Один RunId, SegmentIndex1..5 и единственный RunCoordinator. Первые4 зачистки не публикуют итог. Победа после босса, Defeat выше Victory/Abandoned в одном кадре. Дублировавшийся/устаревший запрос перехода отклоняется. Снимок читается в LateUpdate после запросов текущего кадра. Смертельный снимок вместо перехода даёт Defeat. После фиксации снимка LoadingArena закрывает управление/AI и очищает активные пулы, это граница завершённого боя. Поздние запросы от старого сегмента при LoadingArena игнорируются, изменения старого героя после этой границы не передаются новому.

HP, броня, магазин, резерв, выносливость и выбранное оружие переносятся без пополнения. Максимумы Health100/Armor30/Stamina100/Magazine8 должны совпадать у источника и назначения. PlayerCombatFacade.RestoreForEncounter теперь явно проверяет это до применения снимка. Несовпадение даёт понятную ошибку связывания, молчаливого обрезания/пополнения нет. Улучшения максимумов потребуют отдельной передачи конфигурации, в текущем профиле их нет.

Перезарядка прерывается до переноса без списания резерва. Выбор ножа сохраняется, выносливость затем восстанавливается штатно. Старые оглушение, толчок и защита после попадания не продолжаются в новой сцене. Пустой выбранный пистолет вправе начать новую штатную перезарядку на первом игровом обновлении. Пауза сохраняет scaled timers, потеря фокуса очищает held controls и открывает паузу, возвращение фокуса требует явного продолжения. Возврат домой/новый старт восстанавливают timeScale1. Мёртвый герой через Resume не включает бой.

## Фактические проверки

Windows Unity6000.3.28f1. Полные EditMode discovered/executed/passed{counts['EditMode']}/{counts['EditMode']}/{counts['EditMode']}, PlayMode{counts['PlayMode']}/{counts['PlayMode']}/{counts['PlayMode']}. Failed/skipped/inconclusive0, exit0 в обоих. XML и полные логи {results.relative_to(root).as_posix()}/EditMode.xml, PlayMode.xml. Уникальные fullname и реальные test-case согласованы, старые Foundation assertions сохранены.

Новое EditMode проверяет смертельный снимок до границы перехода и поздние запросы старого сегмента во время управляемой загрузки. Новые PlayMode проверяют настоящее обнаружение на10units и World-преграду, скрытый портал/единственное появление рядом у края/физический зазор, focus pause и оглушение, выбранный нож и пустой магазин с резервом после переноса, точные максимумы и снятую старую защиту, свежую попытку. Десять полных/частичных маршрутов начинаются из Bootstrap/Home с разными RunId и исходами Victory/Defeat/Abandoned. Смерть проверяется также на промежуточном выходе существующим сценарием и вместе с последним убийством босса. Пулы игрока/стрелка/босса реально заполнены перед переходом, после загрузки старые герои/пули/миньоны отсутствуют. Проверены двойные Interact/Leave, пауза и timeScale1.

Это автоматические Editor-сценарии. Новый ручной просмотр обнаружения/портала, полный бой игроком, standalone/Android/Mac и производительность остаются открытыми. Новые сцены и prefab в этом исправлении не менялись, портал и восприятие настраиваются на экземплярах.

## Передача дальше

Ручной просмотр — свежий Play из Bootstrap, StreetRun, до зачистки выхода нет. Подойти к зомби на расстояние около10units на открытой линии, затем зачистить площадку и увидеть голубой портал рядом. Подойти и E. Проверить4 перехода, полицейского, смерть/паузу/повтор.

У1 перед продолжением генератора получить STREET_MAP_AND_BOSS_STRATEGY.md. Новое требование фиксирует географию и варьирует столкновения. Оно меняет прежнюю идею перестановки ModuleId по seed. На1-1/1-2 нужны комнаты2–3 мини-боссов, на1-3 сильный промежуточный босс, на1-4 несколько мини-боссов, на1-5 финальный. Конкретный набор механик/лут ещё проектируется. Текущий фиксированный тестовый маршрут и проверенный каталог остаются основой переходов и клеточной проверки.
'''
report=report.replace('XML и полные логи '+results.relative_to(root).as_posix()+'/EditMode.xml, PlayMode.xml.', 'XML EditMode '+(results/'EditMode.xml').relative_to(root).as_posix()+' и PlayMode '+(final/'PlayMode.xml').relative_to(root).as_posix()+', полные логи рядом.')
report+='\nПервый полный PlayMode89 дал88passed/1failed в '+(results/'PlayMode.xml').relative_to(root).as_posix()+'. Новая проверка focus pause читала StunRemaining в кадре смены timeScale, до последнего Update с прежним deltaTime. Перед началом замера добавлен yield null, затем проверяется точная неподвижность таймера на паузе. Производственный код по результату этого сбоя не менялся. Точечный повтор Focus.xml в финальной папке проверяет1/1, после него полный PlayMode89/89.\n'
(root/'Game/Docs/S3_04B_HANDOFF.md').write_text(report,encoding='utf-8')
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md';s=p.read_text(encoding='utf-8')
s=s.replace('## Surprises & Discoveries',f'- [x] (2026-11-16) S3-04B: ближний портал, обнаружение10.5/14, перенос состояний и10 попыток, EditMode{counts["EditMode"]}/{counts["EditMode"]}, PlayMode{counts["PlayMode"]}/{counts["PlayMode"]}.\n\n## Surprises & Discoveries',1)
s+='\nИтог S3-04B16 ноября. Проверки пройдены, XML и правила состояния описаны в S3_04B_HANDOFF.md. Новая многокомнатная стратегия сохранена отдельно и требует согласованного нового контракта с У1 до генератора. Ручная проверка новых настроек и полноценные карты остаются следующими действиями.\n'
p.write_text(s,encoding='utf-8')
p=root/'Coordination/ROLE_2_STATUS.md'
p.write_text(f'''# S3-04B — 16 ноября2026

StreetRun обнаружение10.5/14, память2; ближний портал после зачистки с World/границами/занятостью и единственным размещением. Уточнены сохранение ресурсов/максимумов и граница LoadingArena. Полные Windows Editor EditMode{counts['EditMode']}/{counts['EditMode']}, PlayMode{counts['PlayMode']}/{counts['PlayMode']}, failed/skipped/inconclusive0, exit0. Проверены10 попыток, реальные активные пулы, исходы/фокус/пауза/новые герои и transient states. Передача S3_04B_HANDOFF.md, XML по ссылкам в ней. Ручная приёмка новых изменений открыта.

Пользователь уточнил целевую структуру: постоянная карта нескольких комнат каждой стадии, случайные составы столкновений, портал после всей карты, мини-боссы1-1/1-2/1-4, сильный босс1-3 и финальный1-5. Документ STREET_MAP_AND_BOSS_STRATEGY.md и оба личных плана обновлены. У1 требуется прочитать уточнение до дальнейшего генератора. Полноценные карты/мини-боссы/лут ещё не реализованы. Следующая ограниченная задача — карта1-1 с несколькими комнатами и новый Encounter-контракт. Локальный коммит явных файлов, без отправки. Ниже история.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
paths=['.agent/S304B_COMMIT_PATHS.txt','.agent/START_STAGE_3_ROLE_1.md','.agent/START_STAGE_3_ROLE_2.md','Coordination/ROLE_2_STATUS.md','Game/Assets/_Game/Scripts/Actors/PlayerCombatFacade.cs','Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs','Game/Assets/_Game/Scripts/Street/StreetSceneLoader.cs','Game/Assets/_Game/Scripts/Street/StreetExitPortal.cs','Game/Assets/_Game/Scripts/Street/StreetExitPortal.cs.meta','Game/Assets/_Game/Tests/EditMode/StreetModuleTests.cs','Game/Assets/_Game/Tests/PlayMode/StreetRunTests.cs','Game/Docs/Plans/S3_RUNTIME_PLAN.md','Game/Docs/S3_04B_HANDOFF.md','Game/Docs/STREET_MAP_AND_BOSS_STRATEGY.md']
(root/'.agent/S304B_COMMIT_PATHS.txt').write_text('\n'.join(paths)+'\n',encoding='utf-8')
print('Evidence and explicit manifest written',counts)
