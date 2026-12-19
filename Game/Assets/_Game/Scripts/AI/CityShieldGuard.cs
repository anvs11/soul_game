using Game.Actors;
using Game.Combat;
using UnityEngine;

namespace Game.AI
{
    internal sealed class CityShieldGuard : EliteEnemy
    {
        public override string EnemyTypeId => "police_guard";
        internal float Shield { get; private set; } = CityBossTuning.GuardShield;
        private SpriteRenderer visor;
        private Vector2 facing;
        private float cooldown;

        internal static CityShieldGuard Spawn(Transform root, Vector2 position)
        {
            var obj = new GameObject("Патруль");
            obj.SetActive(false);
            obj.transform.SetParent(root,false);
            obj.transform.position = position;
            var sprite = obj.AddComponent<SpriteRenderer>();
            sprite.sprite = CityActorArt.Figure("patrol",new Color(.25f,.42f,.75f));
            sprite.sortingOrder = 3;
            var body = obj.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            obj.AddComponent<CircleCollider2D>().radius = .42f;
            obj.AddComponent<ActorIdentity>().SetFaction(CombatFaction.Enemy);
            obj.AddComponent<DamageReceiver>().Configure(CityBossTuning.GuardHealth,0,0);
            var guard = obj.AddComponent<CityShieldGuard>();
            guard.EnableCoverNavigation();
            return guard;
        }

        public override float AdjustDamage(in DamagePacket packet)
        {
            var normal = packet.ProjectileHitNormal ?? ToHero.normalized;
            if (Shield <= 0 || Vector2.Dot(facing,normal) <= 0) return base.AdjustDamage(in packet);
            float multiplier=packet.DamageType is DamageType.Piercing or DamageType.Crush?1.5f:1f;
            Shield = Mathf.Max(0, Shield - packet.Amount*multiplier);
            if (visor != null) visor.enabled = Shield > 0;
            return 0;
        }

        protected override void Tick(float dt)
        {
            facing = ToHero.normalized;
            if (visor != null) visor.enabled = Shield > 0;
            if (Shield > 0)
            {
                visor ??= CreateMarker("Щит патруля",Color.white);
                visor.sprite = CityActorArt.Solid;
                visor.sortingOrder = 4;
                visor.transform.rotation = Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,facing));
                ShowMarker(visor,Body.position+facing*.42f,new Vector2(.16f,.6f+Shield/60),
                    Color.Lerp(Color.red,Color.cyan,Shield/CityBossTuning.GuardShield));
            }
            cooldown -= dt;
            if (!HeroWithin(Body.position,1)) Pursue(3.4f*dt,dt);
            else if (cooldown <= 0) { HurtHero(6); cooldown = 1; }
        }

        protected override void ClearEffects() { if (visor != null) visor.enabled = false; }
    }
}
