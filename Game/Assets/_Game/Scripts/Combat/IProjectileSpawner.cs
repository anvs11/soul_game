using UnityEngine;
namespace Game.Combat
{
    public enum CombatFaction { Neutral, Player, Enemy }
    public readonly struct ProjectileSpawnRequest
    {
        public readonly Vector2 Position, Direction;
        public readonly float Speed, Lifetime, Radius;
        public readonly LayerMask HitMask;
        public readonly int OwnerActorId;
        public readonly CombatFaction Faction;
        public readonly DamagePacket Damage;
        internal readonly bool Arrow;
        internal readonly float BarrelLength;
        // Additive oriented mode: a broadside rectangle for the Clerk staple only.
        // The original constructor keeps every other projectile on the circular cast path.
        internal readonly bool Oriented;
        internal readonly float BroadWidth, Thickness;
        public ProjectileSpawnRequest(Vector2 position, Vector2 direction, float speed, float lifetime,
            float radius, LayerMask hitMask, int ownerActorId, CombatFaction faction, DamagePacket damage, bool arrow=false,
            bool oriented=false, float broadWidth=0, float thickness=0, float barrelLength=0)
        {
            Position = position; Direction = direction; Speed = speed; Lifetime = lifetime;
            Radius = radius; HitMask = hitMask; OwnerActorId = ownerActorId; Faction = faction; Damage = damage; Arrow=arrow;
            BarrelLength=barrelLength;
            Oriented = oriented; BroadWidth = broadWidth; Thickness = thickness;
        }
    }
    public interface IProjectileSpawner { bool TrySpawn(in ProjectileSpawnRequest request); }
}
