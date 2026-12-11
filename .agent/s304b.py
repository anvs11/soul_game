from pathlib import Path
root=Path(__file__).resolve().parent.parent
base=root/'Game/Assets/_Game'
def edit(name,old,new):
 p=base/name;s=p.read_text(encoding='utf-8');assert old in s,name;p.write_text(s.replace(old,new,1),encoding='utf-8')
def create(name,s):
 p=base/name;assert not p.exists();p.write_text(s,encoding='utf-8')
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md'
p.write_text(p.read_text(encoding='utf-8')+'''

## S3-04B и замечания ручного просмотра — 16 ноября2026

Новый запрос увеличивает обнаружение StreetRun8→10.5, потерю11→14, память2 scaled seconds. Настройку применять только к экземплярам нового профиля до Initialize, маска World прежняя. Портал скрыт до уникальных смертей всех обязательных врагов и появляется один раз рядом с героем. Радиусы поиска2.5/3.5, минимум расстояния исключает автоматическое Interact стоя на месте. Кандидат требует свободный круг.65 и открытый отрезок до героя, чтобы не оказаться за стеной. Если локальные16 кандидатов закрыты, искать доступную точку по данным сетки модуля; не открывать портал вне карты. Метка и кольцо появляются только при готовом переходе, повторная смерть не меняет позицию. Старые одноаренные профили используют прежнюю дверь.

Стратегию много-комнатной фиксированной карты сохранить в Game/Docs/STREET_MAP_AND_BOSS_STRATEGY.md. Она меняет будущую задачу генератора на выбор столкновений внутри фиксированной географии. В текущем S3-04B остаётся рабочая тестовая цепочка4 арены+босс, чтобы проверить состояние/переходы без преждевременного производства всех новых боссов и лута.

Для приёмки добавить настоящие проверки обнаружения10units/закрытого луча, появления портала у стены и единственного размещения. Расширить PlayMode десятью попытками с разными исходами на разных сегментах, активными пулами, focus pause/held release, переносом выбора оружия и кратких состояний, неизменными максимумами. Добавить проверку смерти снимка при промежуточной загрузке на уровне координатора, где порядок callback управляем. Смерть после фиксации загрузки требует явного правила — первый переход фиксирует снимок в LateUpdate и прекращает управление/атаки источника, загрузка не является дополнительным боевым кадром. XML и неудачные прогоны сохраняются в новых папках. Ручное прохождение и устройства остаются открытыми.
''',encoding='utf-8')
create('Scripts/Street/StreetExitPortal.cs','''using Game.Actors;
using UnityEngine;
namespace Game.Street
{
    public sealed class StreetExitPortal : MonoBehaviour
    {
        private StreetModuleDefinition definition;
        private Material material;
        public bool IsOpen { get; private set; }
        public void Initialize(StreetModuleDefinition data)
        {
            definition = data;
            GetComponent<SpriteRenderer>().enabled = false;
        }
        public bool TryOpen(PlayerCombatFacade hero)
        {
            if (IsOpen) return true;
            if (hero == null || hero.IsDead) return false;
            Vector2 origin = hero.transform.position;
            for (int ring = 0; ring < 2; ring++)
            {
                for (int step = 0; step < 8; step++)
                {
                    float angle = step * Mathf.PI / 4;
                    Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.5f + ring);
                    if (Available(origin, point)) { Open(point); return true; }
                }
            }
            float bestDistance = float.PositiveInfinity;
            Vector2 best = default;
            for (int y = 0; y < definition.Height; y++)
            {
                for (int x = 0; x < definition.Width; x++)
                {
                    Vector2 point = definition.CellCenter(new Vector2Int(x, y));
                    float distance = (point - origin).sqrMagnitude;
                    if (distance < 4 || distance >= bestDistance || !Available(origin, point)) continue;
                    bestDistance = distance;
                    best = point;
                }
            }
            if (float.IsPositiveInfinity(bestDistance)) return false;
            Open(best);
            return true;
        }
        private bool Available(Vector2 origin, Vector2 point)
        {
            // Bound by the authored module as well as the physical walls.
            Vector2 local = point - definition.GridOrigin;
            if (local.x < .9f || local.y < .9f || local.x > definition.Width * definition.CellSize - .9f ||
                local.y > definition.Height * definition.CellSize - .9f) return false;
            Vector2 offset = point - origin;
            if (Physics2D.Raycast(origin, offset.normalized, offset.magnitude, LayerMask.GetMask("World"))) return false;
            foreach (var collider in Physics2D.OverlapCircleAll(point, .65f))
            {
                if (collider.isTrigger) continue;
                if (collider.gameObject.layer == LayerMask.NameToLayer("World")) return false;
                var receiver = collider.GetComponentInParent<DamageReceiver>();
                if (receiver != null && !receiver.IsDead) return false;
            }
            return true;
        }
        private void Open(Vector2 point)
        {
            transform.position = point;
            IsOpen = true;
            var marker = GetComponent<SpriteRenderer>();
            marker.enabled = true;
            marker.color = new Color(.2f, .8f, 1);
            var ring = gameObject.AddComponent<LineRenderer>();
            material = new Material(Shader.Find("Sprites/Default"));
            ring.sharedMaterial = material;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = .12f;
            ring.startColor = ring.endColor = Color.cyan;
            ring.sortingOrder = 3;
            ring.positionCount = 32;
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16;
                // Exit transform has an authored .8 scale.
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .8f);
            }
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
''')
edit('Scripts/Street/StreetSceneLoader.cs','using Game.Actors;', 'using Game.Actors;\nusing Game.AI;')
edit('Scripts/Street/StreetSceneLoader.cs','            var hero = FindFirstObjectByType<PlayerCombatFacade>();', '''            foreach (var perception in module.GetComponentsInChildren<EnemyPerception>())
            {
                perception.enabled = false;
                perception.Configure(10.5f, 14f, 2f, LayerMask.GetMask("World"));
                perception.enabled = true;
            }
            module.Exit.gameObject.AddComponent<StreetExitPortal>().Initialize(definition);
            var hero = FindFirstObjectByType<PlayerCombatFacade>();''')
edit('Scripts/Sandbox/ArenaController.cs','using Game.UI;', 'using Game.UI;\nusing Game.Street;')
edit('Scripts/Sandbox/ArenaController.cs','            if (exit != null) exit.GetComponent<SpriteRenderer>().color = alive.Count == 0 ? Color.green : Color.red;', '''            if (run != null && run.CurrentRequest.IsStreetRun && !IsBossEncounter && alive.Count == 0)
                exit.GetComponent<StreetExitPortal>().TryOpen(player);
            else if (exit != null && (run == null || !run.CurrentRequest.IsStreetRun))
                exit.GetComponent<SpriteRenderer>().color = alive.Count == 0 ? Color.green : Color.red;''')
edit('Scripts/Sandbox/ArenaController.cs','            if (Vector2.Distance(player.transform.position, exit.position) > 1.5f) return;', '''            if (run.CurrentRequest.IsStreetRun && !exit.GetComponent<StreetExitPortal>().IsOpen) return;
            if (Vector2.Distance(player.transform.position, exit.position) > 1.5f) return;''')
edit('Scripts/Sandbox/ArenaController.cs','            if (hud != null) hud.SetEncounter(alive.Count > 0', '''            if (run != null && run.CurrentRequest.IsStreetRun && !IsBossEncounter)
            {
                bool open = exit.GetComponent<StreetExitPortal>().IsOpen;
                hud.SetEncounter(open ? "Портал открыт рядом. Подойдите и нажмите E" : "Зачистите боевую площадку");
                return;
            }
            if (hud != null) hud.SetEncounter(alive.Count > 0''')
# Resource transfer already carries current values. Reject changed maxima rather than silently grant or truncate them.
edit('Scripts/Actors/PlayerCombatFacade.cs','            receiver.RestoreForEncounter(snapshot.Health, snapshot.Armor);', '''            if (snapshot.MaxHealth != receiver.MaxHealth || snapshot.MaxArmor != receiver.MaxArmor ||
                snapshot.MagazineCapacity != weapon.State.MagazineCapacity || snapshot.MaxStamina != weapon.State.MaxStamina)
                throw new InvalidOperationException("Encounter transfer maxima differ from the destination actor.");
            receiver.RestoreForEncounter(snapshot.Health, snapshot.Armor);''')
print('Portal, Street detection and explicit transfer maxima rule implemented')
