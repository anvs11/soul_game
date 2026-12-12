using Game.Actors;
using Game.Combat;
using UnityEngine;

namespace Game.AI
{
    internal sealed class CityBossRat : EliteEnemy
    {
        private Vector2 food;
        private float biteCooldown;
        internal int Batch { get; set; } = -1;
        internal bool Aggressive { get; set; }
        internal bool CanPoison { get; set; }
        public override string EnemyTypeId => "city_boss_rat";

        internal static CityBossRat Create(Transform parent, Vector2 position, Vector2 food)
        {
            var actor = new GameObject("Крыса");
            actor.SetActive(false);
            actor.transform.SetParent(parent, false);
            actor.transform.position = position;
            actor.transform.localScale = new Vector3(.35f, .25f, 1);
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            actor.AddComponent<CircleCollider2D>().radius = .5f;
            var skin = actor.AddComponent<SpriteRenderer>();
            skin.sprite = CityActorArt.Rat;
            skin.sortingOrder = 3;
            actor.AddComponent<ActorIdentity>().SetFaction(CombatFaction.Enemy);
            actor.AddComponent<DamageReceiver>().Configure(9, 0, 0);
            var rat = actor.AddComponent<CityBossRat>();
            rat.food = food;
            rat.EnableCoverNavigation();
            return rat;
        }

        protected override void Tick(float dt)
        {
            if (Batch >= 0) Skin.color = Aggressive ? Color.red : CityHeavyBoss.BatchTint(Batch,1);
            if (!Aggressive)
            {
                if ((food - Body.position).sqrMagnitude > .45f) Approach(food, 4.1f * dt, dt);
                return;
            }
            biteCooldown -= dt;
            if (!HeroWithin(Body.position, .8f)) Pursue(4.6f * dt, dt);
            else if (biteCooldown <= 0)
            {
                if (HurtHero(4) && CanPoison && Random.value < .10f)
                {
                    var effect = new ActorStatusEffect(ActorId, "rat-poison", ActorStatusKind.Poison,
                        5.1f, poisonDamage: 2);
                    if (HeroStatuses?.TryApply(effect) == true)
                        HeroStatuses.TryApply(new ActorStatusEffect(ActorId, "rat-slow", ActorStatusKind.Slow,
                            5.1f, slowMultiplier: .90f));
                }
                biteCooldown = .8f;
            }
        }
    }
}
