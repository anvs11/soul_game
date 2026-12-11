using System.Collections.Generic;
using Game.Actors;
using Game.Combat;
using Game.Encounters;
using UnityEngine;

namespace Game.AI
{
    internal sealed class CityDistrictEnemy : EliteEnemy
    {
        private enum State { Approach, Warn, Dash, SecondSwing, Attack, Recover }
        private readonly List<CityBossRat> rats = new();
        private State state;
        private string type;
        private float timer, travelLeft;
        private Vector2 aim, payloadPosition, payloadHeading;
        private int bounces, shots;
        private SpriteRenderer cue, payload;
        private ProjectilePool shotsPool;

        public override string EnemyTypeId => type;

        internal static CityDistrictEnemy Create(string type, Transform parent, Projectile projectile)
        {
            var actor = new GameObject(type);
            actor.SetActive(false);
            actor.transform.SetParent(parent, false);
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            actor.AddComponent<CircleCollider2D>().radius = .46f;
            var skin = actor.AddComponent<SpriteRenderer>();
            skin.sortingOrder = 3;
            Color clothing = type switch
            {
                EnemyTypes.CartPusher => new Color(.75f,.49f,.31f),
                EnemyTypes.MarketButcher => new Color(.93f,.89f,.78f),
                EnemyTypes.Cleaner => new Color(.30f,.58f,.78f),
                EnemyTypes.Clerk => new Color(.61f,.48f,.80f),
                EnemyTypes.ManholeThrower => new Color(.49f,.65f,.56f),
                _ => new Color(.64f,.55f,.39f)
            };
            skin.sprite = CityActorArt.Figure(type, clothing);
            actor.AddComponent<ActorIdentity>().SetFaction(CombatFaction.Enemy);
            actor.AddComponent<DamageReceiver>().Configure(type is EnemyTypes.Cleaner or EnemyTypes.MarketButcher ? 30 : 25.5f, 0, .09f);
            var enemy = actor.AddComponent<CityDistrictEnemy>();
            enemy.type = type;
            if (type == EnemyTypes.Clerk)
            {
                enemy.shotsPool = actor.AddComponent<ProjectilePool>();
                enemy.shotsPool.Configure(projectile, 9, CityActorArt.Staple);
            }
            return enemy;
        }

        protected override void Tick(float dt)
        {
            timer -= dt;
            switch (state)
            {
                case State.Approach: BeginWhenReady(dt); break;
                case State.Warn: if (timer <= 0) StartAttack(); break;
                case State.Dash: Dash(dt); break;
                case State.SecondSwing:
                    if (timer <= 0) { Swing(true, ToHero.normalized); Recover(); }
                    break;
                case State.Attack:
                    if (type == EnemyTypes.Clerk) ShootStaple();
                    else MovePayload(dt);
                    break;
                case State.Recover: if (timer <= 0) state = State.Approach; break;
            }
        }

        private void BeginWhenReady(float dt)
        {
            float range = type is EnemyTypes.MarketButcher or EnemyTypes.Cleaner ? 4.7f :
                type == EnemyTypes.RatThrower ? 12f : 7f;
            if (ToHero.sqrMagnitude > range * range || CoverBlocksHero)
            {
                if (type != EnemyTypes.RatThrower || ToHero.sqrMagnitude > range * range)
                    Pursue(2.15f * dt, dt);
                return;
            }
            aim = ToHero.sqrMagnitude > .0001f ? ToHero.normalized : Vector2.down;
            cue ??= CreateMarker("Подготовка атаки", Color.yellow);
            float length = WallDistance(Body.position, aim, Mathf.Min(range, ToHero.magnitude), .18f);
            cue.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            ShowMarker(cue, Body.position + aim * length * .5f,
                new Vector2(length / cue.sprite.bounds.size.x, .13f / cue.sprite.bounds.size.y), new Color(1f,.66f,.17f,.8f));
            SignalWarning();
            timer = .45f;
            state = State.Warn;
        }

        private void StartAttack()
        {
            cue.enabled = false;
            switch (type)
            {
                case EnemyTypes.MarketButcher:
                case EnemyTypes.Cleaner:
                    travelLeft = Mathf.Clamp(ToHero.magnitude - .55f, .35f, 4.5f);
                    state = State.Dash;
                    break;
                case EnemyTypes.Clerk:
                    shots = 0;
                    timer = 0;
                    state = State.Attack;
                    break;
                default:
                    payload ??= CreateMarker("Летящий предмет", Color.white, type != EnemyTypes.CartPusher);
                    payloadPosition = Body.position;
                    payloadHeading = aim;
                    travelLeft = type == EnemyTypes.RatThrower ? Mathf.Min(ToHero.magnitude, 11) : 22;
                    bounces = 0;
                    state = State.Attack;
                    break;
            }
        }

        private void Dash(float dt)
        {
            float moved = Travel(aim, Mathf.Min(travelLeft, 8.5f * dt), dt);
            travelLeft -= moved;
            if (travelLeft > .02f && moved > .01f) return;
            bool cleaner = type == EnemyTypes.Cleaner;
            Swing(cleaner, aim);
            if (!cleaner) { Recover(); return; }
            state = State.SecondSwing;
            timer = .20f;
        }

        private void Swing(bool sector, Vector2 heading)
        {
            SignalWarning();
            if ((!sector || Vector2.Dot(ToHero, heading) >= 0) && HeroWithin(Body.position, 2))
                HurtHero(sector ? 8 : 13);
        }

        private void ShootStaple()
        {
            if (timer > 0) return;
            Vector2 heading = ToHero.sqrMagnitude > .0001f ? ToHero.normalized : aim;
            var request = new ProjectileSpawnRequest(Body.position, heading, 12, 1.5f, .24f,
                World | (1 << HeroMotor.gameObject.layer), ActorId, CombatFaction.Enemy, new DamagePacket(ActorId, 5));
            shotsPool.TrySpawn(in request);
            if (++shots == 3) Recover();
            else timer = .11f;
        }

        private void MovePayload(float dt)
        {
            bool cart = type == EnemyTypes.CartPusher;
            bool rat = type == EnemyTypes.RatThrower;
            float radius = cart ? .46f : .24f;
            float distance = Mathf.Min(travelLeft, (cart ? 10 : rat ? 12 : 11) * dt);
            var wall = Physics2D.CircleCast(payloadPosition, radius, payloadHeading, distance, World);
            if (!rat && HitsHero(payloadPosition, payloadHeading, distance, radius, out float hitDistance)
                && (wall.collider == null || hitDistance < wall.distance))
            {
                StrikeWithPayload(cart);
                Recover();
                return;
            }
            float moved = wall.collider == null ? distance : Mathf.Max(0, wall.distance - .025f);
            payloadPosition += payloadHeading * moved;
            travelLeft -= moved;
            ShowMarker(payload, payloadPosition, cart ? new Vector2(1.05f,.75f) : Vector2.one * .55f,
                cart ? new Color(.72f,.73f,.70f) : new Color(.55f,.64f,.52f));
            if (wall.collider != null)
            {
                if (cart)
                {
                    if (HeroWithin(payloadPosition, 2)) HurtHero(13);
                    Recover();
                }
                else if (rat) LandRat();
                else if (bounces >= 3) Recover();
                else
                {
                    bounces++;
                    if (bounces == 3) travelLeft = 6;
                    payloadHeading = Vector2.Reflect(payloadHeading, wall.normal).normalized;
                }
            }
            else if (travelLeft <= .01f)
            {
                if (rat) LandRat();
                else Recover();
            }
        }

        private void StrikeWithPayload(bool cart)
        {
            if (!HurtHero(cart || bounces == 0 ? 11 : 8)) return;
            if (cart || bounces > 0) HeroMotor.BeginKnockback(payloadHeading, 1);
            if (!cart)
                HeroStatuses?.TryApply(new ActorStatusEffect(ActorId, "manhole/" + Time.fixedTimeAsDouble,
                    ActorStatusKind.Stun, bounces == 0 ? .5f : .3f));
        }

        private void LandRat()
        {
            rats.RemoveAll(rat => rat == null || rat.IsDead);
            if (rats.Count < 2)
            {
                var rat = CityBossRat.Create(transform.parent, payloadPosition, HeroPosition);
                BindSummonedEnemy(rat);
                rat.Aggressive = true;
                rat.CanPoison = true;
                rat.gameObject.SetActive(true);
                rats.Add(rat);
            }
            Recover();
        }

        private void Recover()
        {
            if (payload != null) payload.enabled = false;
            timer = type switch
            {
                EnemyTypes.CartPusher => 1.2f,
                EnemyTypes.Clerk => 1.8f,
                EnemyTypes.ManholeThrower => 1.65f,
                EnemyTypes.RatThrower => 3f,
                _ => 1.5f
            };
            state = State.Recover;
        }

        protected override void ClearEffects()
        {
            if (cue != null) cue.enabled = false;
            if (payload != null) payload.enabled = false;
            if (shotsPool != null) shotsPool.ClearActive();
            foreach (var rat in rats)
                if (rat != null) { rat.gameObject.SetActive(false); Destroy(rat.gameObject); }
            rats.Clear();
        }
    }
}
