from pathlib import Path
import xml.etree.ElementTree as ET
import hashlib,json,subprocess
root=Path(__file__).resolve().parent.parent
results=Path((root/'.agent/S306_FINAL_RESULTS.txt').read_text().strip())
ui=Path((root/'.agent/S306_UI_RESULTS.txt').read_text().strip())
def stats(p):
 t=ET.parse(p).getroot();cases=t.findall('.//test-case')
 assert cases and all(c.get('result')=='Passed' for c in cases),t.attrib
 assert len({c.get('fullname') for c in cases})==len(cases)
 assert t.get('failed')=='0' and t.get('skipped')=='0' and t.get('inconclusive')=='0'
 return len(cases)
assert stats(results/'EditMode.xml')==78
assert stats(results/'PlayMode.xml')==91
assert stats(ui/'PlayMode.xml')==3
export=root/'Game/Docs/Exports/S3_STREET_CATALOG.json'
sha=hashlib.sha256(export.read_bytes()).hexdigest()
report=f'''# S3-06A — интеграция генератора У1 и seed-профиля

16 ноября2026, роль2, ветка feat/stage3-runtime. Получена ветка У1 feat/stage3-layout по07fa6454f732492de949612fa319a6205e3d0f81, включая S3-01/03A/03B/05. Локальное слияние6450940 сохранило наш маршрут0ec3cf4/cef048e. Два add/add-конфликта личных планов разрешены сохранением наших поздних версий с новым пользовательским направлением. Исходники Generation У1 объединены без изменений. Main не обновлялся этой интеграцией.

## Готовое поведение

Из Bootstrap/Home доступен StreetRun с полем seed. Явное целое int32, включая отрицательные и крайние значения, воспроизводит выбор5 Id при каталоге/версиях1/1. Пустое поле получает новый Guid-derived int. Ошибочный текст или выход за int32 оставляет игрока в Home с сообщением. Повреждённая форма каталога/непроходимый Boss отклоняются до загрузки, RunId новой попытки не создаётся. Успех загружает единственный Stage3StreetSandbox с пятью выбранными модулями, сохраняет прежние RunId/ресурсы/портал/приоритет смерти.

Кнопка явно называет режим seed-прототипом. Генератор этой передачи выбирает последовательность геометрических модулей по прежнему контракту. Новое требование постоянной многокомнатной карты и переменных столкновений остаётся целевым направлением из STREET_MAP_AND_BOSS_STRATEGY.md. Сейчас интегрирован именно прототип из текущего поручения S3-06A. Перед следующей итерацией У1 должен прочитать уточнение и согласовать Encounter-контракт.

HUD показывает seed, G1/C1, текущий сегмент и ModuleId. При UsedFallback=true показывает резерв и краткую причину последнего отклонения до100символов. Полная Diagnostic сохраняется в RunCoordinator.StreetGeneration и строке STREET_GENERATED лога. Естественная демонстрация fallback использует64 непроходимые bad-альтернативы и seed0, после20 отказов включается валидный a,b,c,a,boss. В нормальном принятом каталоге все варианты проходимы, поэтому fallback не требуется. Поле seed скрывается на экране результата и возвращается при переходе в убежище.

## API и единая граница

Game.Street.StreetCatalogAsset в Resources/StreetCatalog.asset содержит ссылки на6 принятых StreetModuleDefinition. StreetGenerationAdapter.BuildCatalog(StreetModuleDefinition[]) создаёт неизменяемые ModuleDescriptor/StageCatalog У1 из живых Unity-данных, проверяет форму и наличие prefab. Enum Kind соответствует Entry/Combat/Rest/Boss. Вход/выход/spawn переводятся в Cell без изменения y*width+x. Метод TryGenerate(string,StageCatalog,out GenerationResult,out string) обрабатывает seed/ошибки, вызывает RunGenerator.Generate(seed,catalog,1,1), повторно LayoutValidator.Validate и преобразование пяти выбранных Id через ToRoute(RunLayout). Shape/null/range ошибки становятся отказом до боя. Семантическая проходимость проверяется у выбранных модулей по политике генератора У1, чтобы допустимый fallback оставался возможен. Неиспользованные Entry/Rest прошли отдельную физическую/BFS-проверку S3-04A и reference moduleReview.

RunCoordinator.StartGeneratedStreetRun(GenerationResult,StageCatalog) повторно проверяет результат и только затем вызывает прежнюю границу StartStreetRun(seed,StreetRoute). StreetGeneration удерживает immutable результат текущей попытки. Смена на другой профиль очищает эти метаданные. Fixed API сохранён для отдельной проверки переходов. StartRun по-прежнему игнорирует дубли после ухода из Home, второй координатор не создаётся. Все реальные prefab и данные сцены остаются прежними, Resources ссылается на те же6 asset, которые использует загрузчик.

## Экспорт для У1

Game/Docs/Exports/S3_STREET_CATALOG.json имеет schemaVersion/generatorVersion/contentVersion1/1/1, entry/exit массивы[x,y], spawnCells объекты{{x,y}}. Содержит все6 Id и дополнительную геометрическую информацию origin(-18,-10), cellSize1, actorClearance.45. SHA256 текущих байтов экспорта `{sha}`. После переноса между системами с разными окончаниями строк пересчитать byte SHA вместе с отчётом. Старый Game/Docs/S3_STREET_CATALOG.json сохранён как физическая передача прежнего формата.

Строгая reference-проверка выполнена командой python Setup/Stage3/review_layout_reference.py --catalog Game/Docs/Exports/S3_STREET_CATALOG.json. Отчёт Game/TestResults/s305-reference-c173e8ce/review.json. Python3.13/WindowsAMD64, seed0..999,1000 успехов,0 отказов,0 fallback,81 различная последовательность, moduleReview всех6 без замечаний. Длительность reference3.7144552с, не frame time и не производительность Unity.

Production C# sweep на тех же реальных данных выполнен в StreetGenerationTests.ActualExportMatchesUnityAssetsAndProductionThousandSeedReviewPasses. Он сначала сопоставляет все поля описаний Unity и JSON, затем GenerationSweepReview.Review даёт1000 успехов/0 отказов. Summary/elapsedMs находятся в TestContext вывода XML/лога EditMode. Старые У1 LayoutReviewTests эталона и отрицательные1000 seed также исполнены в полном наборе.

## Реальные Unity-результаты

Windows Editor6000.3.28f1. Создание Resources/экспорта успешно, create.log exit0 в {results.relative_to(root).as_posix()}/. Первый подготовительный Python-скрипт встретил системную cp1251 при чтении UTF-8, исправлен явным encoding; первый Unity executeMethod поэтому не нашёл ещё не созданный helper. Первичный create.log сохранён в папке по .agent/S306_RESULTS.txt. Это подготовительная ошибка, первые тестовые XML не подменялись.

Полные EditMode discovered/executed/passed78/78/78 и PlayMode91/91/91, failed/skipped/inconclusive0, exit0. XML {results.relative_to(root).as_posix()}/EditMode.xml и PlayMode.xml, логи рядом. После ограничения текста причины и добавления финальной демонстрации отдельно выполнен весь GeneratedStreetRunTests:3/3/3, failed/skipped/inconclusive0, exit0, XML {ui.relative_to(root).as_posix()}/PlayMode.xml. Два этих сценария повторяют случаи полного91, третий новый. Всего92 различных PlayMode-случая проверены по двум XML, единого полного XML с total92 не заявляем. EditMode после малой правки UI-текста не повторялся.

Проверены строгий seed, пустое поле, ошибка переполнения, одинаковый маршрут при повторе, реально отличный от фиксированной схемы seed0, испорченный Boss до старта, естественный fallback с видимой причиной в настоящем HUD, forged success до загрузки, сохранение метаданных и5 реальных переходов/один результат/повтор. Старые StreetRunTests меняют только запуск — явно fixed API вместо теперь сгенерированной кнопки Home. Их прежние assertions и Foundation tests сохранены.

## Ручная проверка и остаток

Ручная приёмка этой интеграции ещё открыта. Открыть Bootstrap, Play, ввести0 рядом с кнопкой StreetRun, пройти маршрут. Повторить0 и сравнить Id, попробовать123 и пустое поле, ввести abc и увидеть отказ в Home. Проверить seed/G1/C1 в HUD и прежний ближний портал. Порядок модулей меняется в этом прототипе, состав врагов пока прежний. Full-map география, Encounter-вариативность, мини-боссы/лут остаются отдельной работой. Standalone/Mac/Android и замеры не выполнены.

Для позднего S3-07 У1 получить нашу ветку/hash с этим документом и экспортом, повторить строгую проверку и C# sweep на своей платформе, затем ручной Bootstrap-маршрут и ревью изменения требований. Компактный источник доказательств — этот handoff, исходные XML локальны вне Git. Локальная фиксация интеграции по .agent/S306_COMMIT_PATHS.txt, отправка/merge main отдельным поручением.
'''
(root/'Game/Docs/S3_06_RUNTIME_HANDOFF.md').write_text(report,encoding='utf-8')
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md';s=p.read_text(encoding='utf-8')
s=s.replace('## Surprises & Discoveries','- [x] (2026-11-16) S3-06A: получение07fa645, реальный каталог/1000 seed, seed UI и runtime-интеграция, полные78/91 и отдельные3 UI-сценария пройдены.\n\n## Surprises & Discoveries',1)
s=s.replace('и проверяет весь каталог, включая Entry/Rest, через одно-модульные повторённые контрольные layouts.','и проверяет форму всех описаний. Достижимость выбранных модулей проверяет валидатор У1, Entry/Rest проверены отдельно физическим набором и reference moduleReview.')
s+='\nИтог S3-06A16 ноября. У1 production-компиляция и все Generation tests теперь реально пройдены на Windows. Export schema1 создан отдельно от раннего JSON,1000 seed прошли C# и Python проверку. Кнопка Home явно обозначает seed-прототип, будущая постоянная многокомнатная карта требует Encounter-контракта. Два конфликта личных планов оставили поздние требования пользователя. Первый подготовительный запуск исправлен явным UTF-8, логи сохранены. Полный итог XML78Edit/91Play и дополнительный GeneratedStreetRunTests3/3 приведены в S3_06_RUNTIME_HANDOFF. Ручная/платформенная приёмка открыта.\n'
p.write_text(s,encoding='utf-8')
p=root/'Coordination/ROLE_2_STATUS.md'
p.write_text('''# S3-06A — 16 ноября2026

Локально объединён У1 feat/stage3-layout07fa645, merge6450940, последние личные планы сохранены. Добавлен Resources-каталог, Unity→StageCatalog адаптер, явное seed-поле Home, preflight/повторная валидация в Core, метаданные G1/C1/seed/fallback в HUD/логе. Генератор У1 выбирает5 ModuleId в диагностическом прототипе, целевое уточнение постоянной карты остаётся отдельным следующим контрактом. Экспорт Game/Docs/Exports/S3_STREET_CATALOG.json пригоден для S3-05 У1.

Полные Windows Editor78/78 EditMode и91/91 PlayMode, затем GeneratedStreetRunTests3/3 (два повторных+один новый), failed/skipped/inconclusive0, exit0.92 различных PlayMode по двум XML. Реальный каталог прошёл1000 seed C# и отдельно Python,1000 успехов/81 схема/без замечаний moduleReview. Подробности, SHA, файлы и ограничения — S3_06_RUNTIME_HANDOFF.md. Новая ручная/платформенная приёмка открыта. Для У1 подготовлена передача на S3-07, push не поручен. Ниже история.

---

'''+p.read_text(encoding='utf-8'),encoding='utf-8')
tracked=subprocess.check_output(['git','diff','--name-only'],cwd=root,text=True).splitlines()
paths=[p for p in tracked if p!='Game/ProjectSettings/ProjectSettings.asset']
names=['Game/Assets/_Game/Resources.meta','Game/Assets/_Game/Resources/StreetCatalog.asset','Game/Assets/_Game/Resources/StreetCatalog.asset.meta','Game/Assets/_Game/Scripts/Street/StreetCatalogAsset.cs','Game/Assets/_Game/Scripts/Street/StreetCatalogAsset.cs.meta','Game/Assets/_Game/Scripts/Street/StreetGenerationAdapter.cs','Game/Assets/_Game/Scripts/Street/StreetGenerationAdapter.cs.meta','Game/Assets/_Game/Scripts/Editor/Stage3GenerationSetup.cs','Game/Assets/_Game/Scripts/Editor/Stage3GenerationSetup.cs.meta','Game/Assets/_Game/Tests/EditMode/StreetGenerationTests.cs','Game/Assets/_Game/Tests/EditMode/StreetGenerationTests.cs.meta','Game/Assets/_Game/Tests/PlayMode/GeneratedStreetRunTests.cs','Game/Assets/_Game/Tests/PlayMode/GeneratedStreetRunTests.cs.meta','Game/Docs/Exports/S3_STREET_CATALOG.json','Game/Docs/S3_06_RUNTIME_HANDOFF.md','.agent/S306_COMMIT_PATHS.txt']
paths+=names
for name in names:
 if name.endswith(('.asset','.meta')):
  p=root/name;assert p.exists(),p;p.write_text('\n'.join(line.rstrip() for line in p.read_text(encoding='utf-8-sig').splitlines())+'\n',encoding='utf-8')
(root/'.agent/S306_COMMIT_PATHS.txt').write_text('\n'.join(sorted(set(paths)))+'\n',encoding='utf-8')
print('S3-06 evidence written; export SHA256',sha)
