using System;
using System.Collections.Generic;
using Game.Actors;
using UnityEngine;
namespace Game.Combat
{
    public sealed class Projectile : MonoBehaviour
    {
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
        private readonly Collider2D[] overlaps = new Collider2D[16];
        private ProjectileSpawnRequest request;
        private Action<Projectile> returnToPool;
        private Vector2 position;
        private float remaining;
        private bool active;
        private SpriteRenderer skin;
        private Color originalColor;
        private Sprite originalSprite;
        internal static event Action<int,Vector2> ArrowLanded;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static event Action<Projectile,int,bool?> FlightObserved;
#endif
        public void Launch(in ProjectileSpawnRequest value, Action<Projectile> release)
        {
            request = value; position = value.Position; remaining = value.Lifetime;
            returnToPool = release; active = true;
            transform.position = new Vector3(position.x, position.y, 0);
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * (value.Radius * 2f);
            if (skin == null && TryGetComponent(out skin)) { originalColor = skin.color; originalSprite=skin.sprite; }
            if(skin!=null)
            {
                skin.forceRenderingOff=value.BarrelLength>0;
                skin.sortingOrder=14;
                skin.sprite=value.Arrow?Game.UI.CityIcons.Get("Arrow"):originalSprite;
                if(value.Arrow)
                {
                    transform.localScale=Vector3.one*.64f;
                    transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(value.Direction.y,value.Direction.x)*Mathf.Rad2Deg);
                }
                else if(value.Oriented)
                {
                    // The long side of the sprite spans the broadside width across motion,
                    // so horizontal flight shows the staple's long side vertically.
                    var sprite=skin.sprite;
                    float longAxis=sprite!=null?Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y):1f;
                    transform.localScale=Vector3.one*(value.BroadWidth/Mathf.Max(longAxis,.0001f));
                    transform.rotation=Quaternion.Euler(0,0,
                        Mathf.Atan2(value.Direction.y,value.Direction.x)*Mathf.Rad2Deg+90f);
                }
            }
            if (skin != null) skin.color = value.Damage.DamageType == DamageType.Fire
                ? new Color(1f,.39f,.11f) : value.Damage.DamageType==DamageType.Toxic ? Color.green : value.Arrow?Color.white:originalColor;
            gameObject.SetActive(true);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            FlightObserved?.Invoke(this,request.OwnerActorId,null);
#endif
        }
        private void FixedUpdate()
        {
            if (!active) return;
            float step = Mathf.Min(Time.fixedDeltaTime, remaining);
            Vector2 direction = request.Direction.normalized;
            float distance = request.Speed * step;
            if (request.Oriented)
            {
                if (SweepOriented(direction, distance)) return;
            }
            else
            {
                var filter = new ContactFilter2D { useTriggers = false };
                filter.SetLayerMask(request.HitMask);
                Physics2D.CircleCast(position, request.Radius, direction, filter, hits, distance);
                RaycastHit2D closest = default;
                float nearest = float.PositiveInfinity;
                foreach (var hit in hits)
                {
                    if (!CanStrike(hit.collider, out _)) continue;
                    if (hit.distance >= nearest) continue;
                    closest = hit; nearest = hit.distance;
                }
                if (closest.collider != null)
                {
                    // Disable the hit path before damage can invoke arbitrary scene callbacks.
                    active = false;
                    var receiver = closest.collider.GetComponentInParent<DamageReceiver>();
                    var damage = request.Damage;
                    var impact = new DamagePacket(damage.SourceActorId, damage.Amount, damage.DamageType,
                        damage.AttackId, damage.ProtectionSecondsOverride, closest.normal);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    FlightObserved?.Invoke(this,request.OwnerActorId,receiver!=null);
#endif
                    try { if (receiver != null) receiver.ApplyDamage(in impact); }
                    finally { FinishFlight(closest.centroid-direction*.1f); }
                    return;
                }
            }
            position += direction * distance;
            // Keep the entire cast, including contacts between the actor and muzzle.
            if(skin!=null && request.BarrelLength>0)
                skin.forceRenderingOff=(position-request.Position).sqrMagnitude<request.BarrelLength*request.BarrelLength;
            transform.position = new Vector3(position.x, position.y, 0);
            remaining -= step;
            if (remaining <= 0) FinishFlight(position);
        }

        // Owner / faction / invulnerability rules shared by the circular cast and the oriented sweep.
        private bool CanStrike(Collider2D collider, out DamageReceiver receiver)
        {
            receiver = null;
            if (collider == null) return false;
            var identity = collider.GetComponentInParent<ActorIdentity>();
            if (identity != null && (identity.ActorId == request.OwnerActorId ||
                (request.Faction != CombatFaction.Neutral && identity.Faction == request.Faction))) return false;
            receiver = collider.GetComponentInParent<DamageReceiver>();
            if (receiver != null && !receiver.CanReceiveHits) return false;
            return true;
        }

        // Continuous-style sub-stepped box sweep for oriented projectiles only: sample the
        // rectangle along the flight path so a fast broadside shape cannot tunnel through walls.
        private bool SweepOriented(Vector2 direction, float distance)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(request.HitMask);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var size = new Vector2(request.Thickness, request.BroadWidth); // local X follows flight
            float sliceMax = Mathf.Min(request.Thickness, request.BroadWidth) * .5f;
            int steps = Mathf.Max(1, Mathf.Min(16, Mathf.CeilToInt(distance / Mathf.Max(sliceMax, .01f))));
            float slice = distance / steps;
            Collider2D closestCollider = null;
            DamageReceiver closestReceiver = null;
            float closestAlong = float.PositiveInfinity;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 center = position + direction * (slice * i);
                int count = Physics2D.OverlapBox(center, size, angle, filter, overlaps);
                for (int index = 0; index < count; index++)
                {
                    var collider = overlaps[index];
                    if (!CanStrike(collider, out var receiver)) continue;
                    float along = Vector2.Dot((Vector2)collider.bounds.center - position, direction);
                    if (along >= closestAlong) continue;
                    closestCollider = collider; closestReceiver = receiver; closestAlong = along;
                }
            }
            if (closestCollider == null) return false;
            // Disable the hit path before damage can invoke arbitrary scene callbacks.
            active = false;
            var damage = request.Damage;
            var impact = new DamagePacket(damage.SourceActorId, damage.Amount, damage.DamageType,
                damage.AttackId, damage.ProtectionSecondsOverride, -direction);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            FlightObserved?.Invoke(this,request.OwnerActorId,closestReceiver!=null);
#endif
            try { if (closestReceiver != null) closestReceiver.ApplyDamage(in impact); }
            finally { FinishFlight(position + direction * Mathf.Max(0, closestAlong)); }
            return true;
        }
        private void FinishFlight(Vector2 end)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(active) FlightObserved?.Invoke(this,request.OwnerActorId,false);
#endif
            bool arrow=request.Arrow;
            int owner=request.OwnerActorId;
            Despawn();
            if(arrow) ArrowLanded?.Invoke(owner,end);
        }
        public void Despawn()
        {
            var release = returnToPool;
            ResetState();
            release?.Invoke(this);
        }
        public void ResetState()
        {
            if(skin!=null)skin.forceRenderingOff=false;
            active = false; remaining = 0; position = default; request = default;
            returnToPool = null; hits.Clear();
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            gameObject.SetActive(false);
        }
    }
}
