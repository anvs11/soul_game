# CITY · Art Polish V3: техническая приёмка

Проверенная ревизия: b421bf973151eb55e742abd103fb5d54be9206a1 (release/city-deploy-1). Unity 6000.3.28f1.

| Проверка | Результат | Источник |
|---|---|---|
| EditMode | 203/203, без пропусков и падений | Game/TestResults/v3-edit/results.xml |
| PlayMode | 229/229, без пропусков и падений | Game/TestResults/v3-play/results.xml |
| WebGL | Succeeded, ошибок: 0, предупреждений: 1, 317,47 с | Game/Builds/CityDeploy/Web/20261220-170210-5db2c3ed/build-report.json |
| Галерея | 4 422 игровых кадра с совпадающей ревизией; 39 временных серий без одинаковых отметок времени | Game/TestResults/v3-play/galleries |
| Студия хвата | Сравнение до и после: по 32 позы и по 64 строки контроля контакта, в каждой серии есть исходные и диагностические PNG | Game/TestResults/v3-officer-final/officer и Game/TestResults/v3-play/officer |
| Звук | 32 WAV и диагностический отчёт кэша | Game/TestResults/v3-play/sound |

Web-плеер: Game/Builds/CityDeploy/Web/20261220-170210-5db2c3ed/player. Журнал: Game/TestResults/v3-web-20261220-200201.log, Unity завершилась с кодом 0 и отметкой CITY_WEB_BUILD_OK. Предупреждение CS0414: неиспользуемое поле CityEliteArt.vertical. В сборку вошли Bootstrap, Home и Stage4StreetMap.

Локальный HTTP smoke: все шесть ресурсов вернули 200, MIME, Brotli и размеры корректны; скачан весь WASM.

Выходы упаковщика: Game/TestResults/CITY_ART_POLISH_V3_REVIEW.zip (полный набор) и Game/TestResults/CITY_ART_POLISH_V3_HIGHLIGHTS.zip (выжимка). Результат упаковки и распаковки проверяется отдельно; наличие этого отчёта само по себе не подтверждает архивы.

Ручная проверка не заменяется автоматическими прогонами: отдельно посмотреть старт в браузере, звук, читаемость боёв, повороты персонажей, игру до конца CITY и баланс. Ничего не опубликовано.