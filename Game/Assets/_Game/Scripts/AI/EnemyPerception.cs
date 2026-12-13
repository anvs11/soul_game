using System;
using System.Collections.Generic;
using Game.Actors;
using Game.Combat;
using UnityEngine;
namespace Game.AI
{
    // Add only to a Stage 2 variant. Its absence preserves Stage 1 behavior.
    [DisallowMultipleComponent]
    public sealed class EnemyPerception : MonoBehaviour
    {
        [SerializeField, Min(.001f)] private float detectionRadius = 8f;
        [SerializeField, Min(.001f)] private float lossRadius = 11f;
        [SerializeField, Min(.001f)] private float memorySeconds = 2f;
        [SerializeField] private LayerMask obstructionMask = ~0;
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
        private TargetAwareness state;
        private float stunUntil;
        internal bool Stunned => Time.time<stunUntil;
        internal void Stun(float seconds) => stunUntil=Mathf.Max(stunUntil,Time.time+seconds);
        private Transform target;
        private DamageReceiver targetHealth;
        private CoverNavigation coverRoute;
        public bool HasTarget => isActiveAndEnabled && State.HasTarget && TargetAvailable;
        public bool HasLineOfSight { get; private set; }
        public Vector2 PursuitPosition { get; private set; }
        public double SecondsWithoutSight => State.SecondsWithoutSight;
        private TargetAwareness State => state ?? (state = new TargetAwareness(detectionRadius, lossRadius, memorySeconds));
        private bool TargetAvailable => target != null && target.gameObject.activeInHierarchy && targetHealth != null
            && targetHealth.isActiveAndEnabled && !targetHealth.IsDead;
        internal void EnableCoverNavigation()
        {
            coverRoute = new CoverNavigation(GetComponent<Rigidbody2D>());
            state = new TargetAwareness(detectionRadius, lossRadius, 4.5f);
        }

        internal Vector2 Approach(Vector2 directHeading) =>
            coverRoute == null ? directHeading : coverRoute.Heading(PursuitPosition);
        public void Configure(float detection, float loss, float memory, LayerMask mask)
        {
            if (isActiveAndEnabled) throw new InvalidOperationException("Configure perception before activation.");
            var validated = new TargetAwareness(detection, loss, memory);
            detectionRadius = detection; lossRadius = loss; memorySeconds = memory; obstructionMask = mask;
            state = validated; ResetMemory();
        }
        private Vector2 lastKnown, searchHeading;
        private void OnEnable() { ResetMemory(); WeaponController.Fired += Hear; }
        private void OnDisable() { stunUntil=0; WeaponController.Fired -= Hear; ResetMemory(); }

        internal void Hear(WeaponController sender, Vector2 position)
        {
            if (coverRoute == null || sender == null || sender.transform != target || !TargetAvailable ||
                Vector2.Distance(position,transform.position)>sender.Noise) return;
            State.Observe(0,true,true,0);
            Remember(position);
        }

        private void Remember(Vector2 point)
        {
            lastKnown = PursuitPosition = point;
            searchHeading = (point-(Vector2)transform.position).normalized;
        }
        public void ResetMemory()
        {
            state?.Reset(); target = null; targetHealth = null;
            HasLineOfSight = false; PursuitPosition = default; hits.Clear();
        }
        public bool Tick(Transform player, DamageReceiver health, float scaledDelta)
        {
            if (!isActiveAndEnabled) { ResetMemory(); return false; }
            if (target != player || targetHealth != health) ResetMemory();
            target = player; targetHealth = health;
            if (!TargetAvailable) { ResetMemory(); return false; }
            Vector2 offset = (Vector2)target.position - (Vector2)transform.position;
            HasLineOfSight = offset.sqrMagnitude <= lossRadius * lossRadius && Visible(offset);
            bool tracked = State.Observe(!HasLineOfSight && coverRoute != null ? 0 : offset.sqrMagnitude,
                HasLineOfSight,true,scaledDelta);
            if (tracked && HasLineOfSight) Remember(target.position);
            else if (tracked && coverRoute != null && SecondsWithoutSight >= 3)
                PursuitPosition = lastKnown + searchHeading * 1.8f;
            if (!tracked) PursuitPosition = default;
            return tracked;
        }
        private bool Visible(Vector2 offset)
        {
            if (offset.sqrMagnitude < .000001f) return true;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(obstructionMask);
            Physics2D.Raycast(transform.position, offset.normalized, filter, hits, offset.magnitude);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(target)) continue;
                var prop = hit.collider.GetComponentInChildren<Game.StreetMap.CityProp>();
                if (prop != null && !prop.BlocksSight) continue;
                if (hit.collider.GetComponentInParent<ActorIdentity>() != null || hit.collider.GetComponentInParent<SandboxEnemy>() != null) continue;
                return false;
            }
            return true;
        }
    }

    // Only attach to ordinary actors on CITY maps. The AI has already chosen a velocity.
    [DefaultExecutionOrder(100)]
    internal sealed class CitySpacing : MonoBehaviour
    {
        private static readonly List<CitySpacing> crowd=new();
        private Rigidbody2D body;
        private DamageReceiver health;
        private JumpingEnemy jumper;
        private EnemyPerception senses;
        private void OnEnable()
        {
            body=GetComponent<Rigidbody2D>();
            health=GetComponent<DamageReceiver>();
            jumper=GetComponent<JumpingEnemy>();
            senses=GetComponent<EnemyPerception>();
            crowd.Add(this);
        }
        private void OnDisable()=>crowd.Remove(this);
        private void FixedUpdate()
        {
            if(health.IsDead || (senses!=null && senses.Stunned) ||
                (jumper!=null && jumper.Phase!=JumpingEnemy.AttackPhase.Chase)) return;
            Vector2 pushAway=Vector2.zero;
            foreach(var other in crowd)
            {
                if(other==this || other.health.IsDead || other.gameObject.scene!=gameObject.scene ||
                    other.jumper!=null && other.jumper.Phase==JumpingEnemy.AttackPhase.Dash) continue;
                Vector2 v=body.position-other.body.position;
                if(v.sqrMagnitude>=.81f)continue;
                if(v.sqrMagnitude<.00001f) v=GetInstanceID()<other.GetInstanceID()?Vector2.left*.01f:Vector2.right*.01f;
                pushAway+=v.normalized*(.9f-v.magnitude);
            }
            body.linearVelocity+=Vector2.ClampMagnitude(pushAway*4,1.35f);
        }
    }
}
