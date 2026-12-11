# S2-05 и S2-06 — бочка и полицейский с тремя стадиями


ExecPlans по .agent/PLANS.md, 15 ноября 2026, база6b08b4a. Пользователь принял S2-04 вручную, поручил оба блока и подтвердил закрытый Unity. Через уточнение выбрал три стадии полицейского со щитоносцами вместо скопированного старого двухфазного запроса. Этот документ задаёт общую ориентацию, ниже два отдельных milestone, передача каждого отдельная.

## Purpose / Big Picture


Игрок может взорвать отдельную бочку настоящим оружием, получить урон/отбрасывание/оглушение движения2с со звёздочками, укрыться за стеной. Отдельный большой полицейский катится, стреляет двумя пистолетами, призывает фиксированных щитоносцев и на третьей стадии вращается три раза. Проверка в отдельных preview, маршрут/основные сцены подключает У2 позже.

## Progress


- [x] Прочитаны S2-04 и будущие требования, ручная S2-04 принята, три стадии подтверждены пользователем.
- [ ] S2-05 компоненты, prefab, отдельная preview и содержательные тесты.
- [ ] S2-06 definition, полицейский, щитоносец, независимые prefab/preview и тесты.
- [ ] Полный EditMode/PlayMode с XML, две передачи и статус ROLE_1.
- [ ] Ручной просмотр новых preview, независимое ревью и Android остаются открытыми до фактической проверки.

## Surprises & Discoveries


Для движущихся врагов нужна поздняя физическая обработка толчка, иначе AI перезаписывает скорость. Новый EnemyKnockback.Begin(direction,distance,duration) с DefaultExecutionOrder100 применяется после AI; он не требует изменения AI/prefab, добавляется по попаданию. Общий ActorMotor2D получает Stun(seconds), StunRemaining и маску добровольного движения, собственный толчок по-прежнему имеет приоритет. Список общих изменений заранее зафиксирован — Actors/ActorMotor2D.cs и новые Actors/EnemyKnockback.cs, StunStars.cs. Контракт/Core/сцены У2 не затрагиваются.

## Decision Log


15 ноября — бочка HP1, radius3.5, damage50, knockback3 за.2с, stun2с от принятого попадания. За стеной/за радиусом эффекта нет, дедупликация DamageReceiver, другие бочки исключены. Убитые получают принятую смерть, принудительное перемещение применяется к выжившим. Оглушение блокирует Move, атака/пауза доступны. Повторное оглушение продлевает остаток до max, время scaled, смерть/disable очищают. Визуализация собственными процедурными звёздами и кольцом взрыва.

15 ноября — полицейский HP600, пороги400/200 включительно, переходы монотонны и учитывают перескок обоих порогов. Фаза1 кувырок+обоймы, фаза2 добавляет2 щитоносцев, фаза3 до4 и три оборота с огнём. Лимит живых призванных4, щит15 фиксирован от исходных30 брони. Базовая броня щита действует как DamageReceiver.Armor со всех сторон, фронтальная геометрия пока визуальная. HPщитоносца30, скорость4, подъём.8с. Каждый щитоносец представлен собственным IEnemyTarget, базовый SandboxEnemy внутри инициализируется с null registry, чтобы не было двойной регистрации.

15 ноября — босс root scale1, силуэт4×5, collider radius2, два пистолета. Windup.7, RollSpeed10/RollDuration.65, контактный урон20 и толчок2 один раз. После кувырка по8 патронов из каждого пистолета, интервалпар.12, reload2с. На фазе3 SpinDuration3с, ровно3 оборота, парапуль каждые.08с. BulletSpeed7/lifetime4/radius.12/damage10, собственный пул128. Таймеры scaled. Направление кувырка фиксировано при подготовке. Текущая атака завершается в своём зафиксированном режиме, новые HP-стадии определяют следующий кувырок. Смерть/disable/смена цели очищают атаки, пули и миньонов. HP при повторном включении не сбрасывается.

## Outcomes & Retrospective


В работе. Две независимые передачи фиксируют реальную готовность. Механики boss/userизменение приоритетны над старой формулировкой «без призыва». Основной маршрут S2-07 остаётся следующей интеграцией.

## Context and Orientation


DamageReceiver выдаёт DamageApplied, Projectile/MeleeAttack наносят DamagePacket. Barrel использует эти точки без IEnemyTarget. TargetRegistry/AutoAimSelector уже обобщены на IEnemyTarget. SandboxEnemy может обслуживать внутреннее движение щитоносца с registry=null. ProjectilePool позволяет ограничение и очистку при выключении. ActorMotor2D уже умеет контролируемый толчок со стенами. Новые компоненты используют Rigidbody2D/World и штатную UI/ввод героя.

## Plan of Work


Milestone S2-05 добавляет ExplosiveBarrel, EnemyKnockback и StunStars, расширяет ActorMotor2D. По принятой смерти бочки один взрыв, OverlapCircle собирает receivers, World raycast проверяет стену, пакет нейтрален к фракциям, другие бочки пропускаются. Эффекткольцо виден. Новый prefab с .meta и отдельная BarrelPreview с настоящим героем/зомби создаются через Unity.

Milestone S2-06 добавляет PoliceBossDefinition, PoliceBoss и ShieldMinion. Boss state machine Windup/Roll/Burst/Reload/Spin/Dead. Configure до активации, Initialize(TargetRegistry,Transform) сбрасывает атаку/пул/призыв, сохраняет здоровье. Пара пуль потребляет магазин только после успешного спавна, полный пул не выдаёт ложный выстрел. Создать новые Boss/Shield prefab и PoliceBossPreview, основные сцены У2/Core не сохранять. Предусмотреть диагностическую кнопку/клавишу нанесения урона боссу для ручного просмотра порогов, явно обозначенную в preview.

## Concrete Steps


Из корня soul_game скрыто запускать разрешённый Unity.exe C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe. Assets через Editor-команду -batchmode -quit -projectPath <root>/Game -executeMethod Game.Editor.HazardBossAssets.Create -logFile <новаяпапка>/create.log. Тесты отдельно -batchmode -nographics -runTests -testPlatform EditMode и PlayMode с projectPath и новыми XML/логами. Диагностические сцены в Build Settings не добавлять. Локальный коммит явными путями после diff, push отдельно.

## Validation and Acceptance


Бочка проверяется на нескольких целях/нескольких collider, повторном попадании, стене/радиусе, исключении цепи/счётчика, паузе/оглушении/смерти/выгрузке. Звёзды исчезают после2 scaled seconds и при смерти/disable. Босс проверяется на точных400/200, одном ударе через оба порога, однократных событиях/смерти, pause/disable/repeat, ограничении пула и живых миньонов, фиксированном щите, кувырке со стеной и очистке. Итоговые discovered/executed/passed/failed/skipped берутся из XML, нулевые counts не принимаются.

## Idempotence and Recovery


Создание только новых assets, повтор при частичном результате использует сохранённые definitions и не заменяет прежние prefab. Ошибки/логи остаются. Не удалять Library/lock/историю. При смерти или выгрузке принадлежащие объекты немедленно отключаются и уничтожаются, таймеры/подписки очищаются.

## Artifacts and Notes


Итоги S2_05_HANDOFF.md и S2_06_HANDOFF.md, новые отдельные ExecPlan-копии этого документа с обозначением milestone, ROLE_1_STATUS. Независимое ревью У1 и устройство Android не подтверждены. User-defined future reference FUTURE_POLICE_BOSS_AND_STUN.md сохраняется с выбранными здесь конкретными параметрами.

## Interfaces and Dependencies


ActorMotor2D.Stun(float), EnemyKnockback.Begin(Vector2,float,float), ExplosiveBarrel.Configure(radius,damage,knockback,stun,worldMask), PoliceBoss.Configure(definition,pool,minionPrefab,worldMask), Initialize(registry,player), ShieldMinion.Initialize(registry,player). Новые типы целей реализуют существующий IEnemyTarget. World8, projectilemaskAll, без сторонних пакетов.

## Revision Note


15 ноября — исходный план после явного выбора трёх стадий пользователем. Численные параметры выбраны исполнителем для проверяемого прототипа и вынесены в definition.
