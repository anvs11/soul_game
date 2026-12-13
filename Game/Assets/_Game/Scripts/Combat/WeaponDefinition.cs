using UnityEngine;
namespace Game.Combat
{
    [CreateAssetMenu(menuName = "Game/Weapons/Pistol")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int magazineCapacity = 8;
        [SerializeField, Min(0)] private int initialReserve = 16;
        [SerializeField, Min(.001f)] private float damage = 10f;
        [SerializeField, Min(.001f)] private float shotInterval = .25f;
        [SerializeField, Min(.001f)] private float reloadSeconds = 1f;
        [SerializeField, Min(.001f)] private float projectileSpeed = 25f;
        [SerializeField, Min(.001f)] private float projectileLifetime = 2f;
        [SerializeField, Min(.001f)] private float projectileRadius = .08f;
        private static readonly System.Collections.Generic.Dictionary<CityFirearm,WeaponDefinition> Extras = new();
        internal static WeaponDefinition Extra(CityFirearm family)
        {
            if (Extras.TryGetValue(family,out var cached) && cached!=null) return cached;
            var weapon=CreateInstance<WeaponDefinition>();
            weapon.hideFlags=HideFlags.HideAndDontSave;
            weapon.name=family.ToString();
            (weapon.magazineCapacity,weapon.initialReserve,weapon.damage,weapon.shotInterval,
                weapon.reloadSeconds,weapon.projectileSpeed,weapon.projectileLifetime) = family switch
            {
                CityFirearm.Rifle => (30,0,10f,.14f,1.65f,26f,1f),
                CityFirearm.Shotgun => (6,0,7f,.85f,1.6f,19f,.36f),
                CityFirearm.Bow => (1,5,12f,.25f,.38f,18f,1.4f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(family))
            };
            return Extras[family]=weapon;
        }
        public float TargetRange => projectileSpeed * projectileLifetime;
        public int MagazineCapacity => magazineCapacity;
        public int InitialReserve => initialReserve;
        public float Damage => damage;
        public float ShotInterval => shotInterval;
        public float ReloadSeconds => reloadSeconds;
        public float ProjectileSpeed => projectileSpeed;
        public float ProjectileLifetime => projectileLifetime;
        public float ProjectileRadius => projectileRadius;
    }
}
