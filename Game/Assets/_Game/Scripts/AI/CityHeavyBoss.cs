using Game.Actors;
using Game.Combat;
using Game.Encounters;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss : EliteEnemy
    {
        private ProjectilePool pool;
        private int district;
        public override string EnemyTypeId => EnemyTypes.HeavyBoss;

        internal static CityHeavyBoss Create(Transform parent, Projectile template, int district,
            Vector2 arenaCenter = default)
        {
            var actor = new GameObject("City boss");
            actor.SetActive(false);
            actor.transform.SetParent(parent, false);
            var skin = actor.AddComponent<SpriteRenderer>();
            Color clothing = district switch { 0 => new Color(.23f,.44f,.67f), 1 => new Color(.89f,.88f,.76f),
                3 => new Color(.48f,.75f,.31f), _ => new Color(.62f,.43f,.83f) };
            skin.sprite = CityActorArt.Boss(district, clothing);
            skin.sortingOrder = 3;
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            actor.AddComponent<CircleCollider2D>().radius = CityBossTuning.BodyRadius;
            actor.AddComponent<ActorIdentity>().SetFaction(CombatFaction.Enemy);
            actor.AddComponent<DamageReceiver>().Configure(CityBossTuning.Health, 0, .09f);
            var boss = actor.AddComponent<CityHeavyBoss>();
            boss.district = district;
            boss.arenaCenter = arenaCenter;
            boss.pool = actor.AddComponent<ProjectilePool>();
            boss.pool.Configure(template, 128);
            return boss;
        }

        protected override void Tick(float dt) => TickDistrictBoss(dt);

        public override float AdjustDamage(in DamagePacket packet) =>
            base.AdjustDamage(in packet) * (CoreOpen ? 1.5f : 1);

        protected override void ClearEffects()
        {
            if (pool != null) pool.ClearActive();
            ClearDistrictEffects();
            ClearPolice();
            ClearAcid();
            phase = Phase.Chase;
        }
    }
}
