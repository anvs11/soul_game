from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parent.parent
results=Path((root/'.agent/S207_FEEDBACK_RESULTS_PATH.txt').read_text().strip())
t=ET.parse(results/'PlayMode.xml').getroot()
assert len(t.findall('.//test-case'))==81 and t.get('passed')=='81' and t.get('failed')=='0' and t.get('skipped')=='0' and t.get('inconclusive')=='0',t.attrib
xml=(results/'PlayMode.xml').relative_to(root).as_posix()
initial=Path((root/'.agent/S207_FEEDBACK_INITIAL_RESULTS_PATH.txt').read_text().strip())
p=root/'Game/Docs/Plans/S2_07_ROUTE_PLAN.md'
s=p.read_text(encoding='utf-8')
s=s.replace('- [ ] Исправить направление и исчезновение дочерних спрайтов; пройти новые сценарии и регрессии, обновить передачу/статус и локальную фиксацию.','Результат: направление исправлено, дочерние спрайты исчезают, новые сценарии и полный PlayMode81/81 прошли. XML и подробности внесены в передачу, локальная фиксация только своих путей.')
s=s.replace('## Surprises & Discoveries','- [x] (2026-11-15) Исправлены замечания ручной проверки: направление атаки после смерти цели и дочерние метки, PlayMode81/81.\n\n## Surprises & Discoveries',1)
s+='\nИтог дополнения: три новые проверки используют действительный WeaponController и ввод через ActorMotor из Bootstrap, оба оружия взрывают бочку после разворота от погибшего врага. Третья проверка подтверждает отсутствие дочерних спрайтов после смерти и disable/enable. Прежние78 сценариев также проходят. Новая ручная приёмка исправлений остаётся открытой.\n'
s+='\nПервый прогон исправлений дал80/81: единственный провал — AutoAimEnemyTests.AimUsesMovementUntilFirstTargetThenKeepsLastTargetDirection, который явно закреплял прежнее игнорирование движения после первого наведения. Изменение смысла записано: тест переименован AimFollowsMovementWithoutTargetAndKeepsEnemyPriority, проверяет приоритет живого врага над движением, сохранение направления после смерти без движения, разворот по движению и сохранение нового направления после остановки. Assertions не удалены, Foundation не менялись. После этого полный прогон81/81.\n'
p.write_text(s,encoding='utf-8')
p=root/'Game/Docs/S2_07_HANDOFF.md'
s=p.read_text(encoding='utf-8')
note=f'''## Исправления по ручной проверке — 15 ноября 2026

База `ea37c0d`. Пользователь увидел белые объекты после зачистки и не смог взорвать бочку. Белые объекты — GunMarkL/R и JumpMark из дочерних SpriteRenderer сцены, не реализованная добыча. JumpingEnemy/ShootingEnemy.Die раньше скрывали только root; теперь выключают все дочерние SpriteRenderer, включая неактивные. Disable/enable погибшего не возвращает метки. Сцены, prefab, счётчик и система подбора не менялись.

WeaponController.hasAimedAtTarget оставался true после первого найденного врага и блокировал направление по движению навсегда. При отсутствии цели герой продолжал бить/стрелять по последнему направлению, несмотря на разворот к бочке. Удалён этот постоянный флаг. При доступной цели прежний AutoAimSelector имеет приоритет; без цели ненулевое движение обновляет aim, после остановки последнее направление сохраняется. Бочка не получает IEnemyTarget и не включается в зачистку.

Для повторной ручной проверки начать свежую попытку через Bootstrap/Home, зачистить арену, подойти к красной бочке, сделать короткий шаг к ней и нажать Space. Q переключает нож/пистолет, оба проверены. Удар ножом должен попасть в пределах1.2units; попадание вызывает один взрыв, вблизи герой теряет броню/HP, отлетает и получает2с оглушения. Автоматического наведения на бочку не добавляли. На местах погибших стрелка/прыгуна не остаются белые предметы. Изменения требуют повторной ручной оценки пользователем.

Новые автоматические сценарии: AfterTargetDeathMovementAimsKnifeIntoActualBarrel, AfterTargetDeathMovementAimsBulletIntoActualBarrel и DefeatedVariantsHideAllVisualMarkers. Все начинают из Bootstrap/Home в настоящей сцене; первые два сначала получают реальное наведение на живого врага справа, убивают врагов, разворачиваются вниз к бочке через существующий motor, останавливаются и атакуют. Проверяют один реальный взрыв, HP80/броню0, оглушение и нулевой счётчик. Третий проверяет все дочерние спрайты до/после смерти и повторного включения.

Windows Editor6000.3.28f1, полный PlayMode discovered/executed/passed81/81/81, failed/skipped/inconclusive0, exit0. XML `{xml}`, лог PlayMode.log рядом. Предыдущие78 сценариев входят в81 и проходят; это единый полный прогон. EditMode40/40 относится к предшествующей интеграции и после этих точечных runtime-правок не повторялся. Android/standalone и новое ручное подтверждение открыты. Локальный список `.agent/S207_FEEDBACK_COMMIT_PATHS.txt`, без push/merge.

---

'''
s=s.replace('\n\n15 ноября 2026.', '\n\n'+note+'15 ноября 2026.',1)
s+=f'\nПервый XML исправлений `{(initial/"PlayMode.xml").relative_to(root).as_posix()}`: discovered/executed81/81, passed80, failed1, skipped/inconclusive0, exit2. Единственный провал был прежним ожидаемым правилом фиксированного направления в AutoAimEnemyTests.AimUsesMovementUntilFirstTargetThenKeepsLastTargetDirection. Это правило изменено явно: тест переименован AimFollowsMovementWithoutTargetAndKeepsEnemyPriority, проверяет приоритет живой цели, сохранение направления стоя, разворот без цели и сохранение нового направления после остановки. Foundation не менялись. Финальный XML выше81/81.\n'
p.write_text(s,encoding='utf-8')
p=root/'Coordination/ROLE_2_STATUS.md'
p.write_text('''# S2-07 — исправления по ручной проверке, 15 ноября 2026

Исправлены оставшиеся белые метки стрелка/прыгуна после смерти и зафиксированное направление оружия после исчезновения цели. Без доступного врага направление теперь следует движению, стоя сохраняется; живая цель по-прежнему имеет приоритет. Бочка остаётся вне реестра/счётчика. Полный Windows PlayMode81/81, failed/skipped/inconclusive0, exit0, XML и новые три реальных сценария оружия/маркеров в Game/Docs/S2_07_HANDOFF.md. EditMode40/40 — предыдущая интеграция, сейчас не повторялся. Новая ручная приёмка и Android/standalone открыты. Сцены/prefab/v0.1 не менялись, локальная фиксация без push.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
paths=['.agent/S207_FEEDBACK_COMMIT_PATHS.txt','Coordination/ROLE_2_STATUS.md','Game/Assets/_Game/Scripts/AI/JumpingEnemy.cs','Game/Assets/_Game/Scripts/AI/ShootingEnemy.cs','Game/Assets/_Game/Scripts/Combat/WeaponController.cs','Game/Assets/_Game/Tests/PlayMode/Stage2RouteIntegrationTests.cs','Game/Docs/Plans/S2_07_ROUTE_PLAN.md','Game/Docs/S2_07_HANDOFF.md']
paths.append('Game/Assets/_Game/Tests/PlayMode/AutoAimEnemyTests.cs')
(root/paths[0]).write_text('\n'.join(paths)+'\n',encoding='utf-8')
print('Feedback evidence and explicit nine-file manifest written')
