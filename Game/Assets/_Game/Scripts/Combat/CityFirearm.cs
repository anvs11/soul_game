namespace Game.Combat
{
    public enum CityFirearm { Pistol, SubmachineGun, Carbine, Rifle, Shotgun, Bow }
    internal enum CityBlade { Knife, Katana, Hammer }
    internal enum CityModule { Standard, Handling, Fire, Toxic, Piercing }

    internal readonly struct MeleeWeaponDefinition
    {
        internal readonly float Damage, Range, Arc, Cost, Interval;
        private MeleeWeaponDefinition(float damage,float range,float arc,float cost,float interval)
        {
            Damage=damage; Range=range; Arc=arc; Cost=cost; Interval=interval;
        }

        internal static MeleeWeaponDefinition For(CityBlade id, bool finisher=false) => id switch
        {
            CityBlade.Katana => finisher ? new(26,1.85f,175,21,.48f) : new(13,1.55f,125,16,.22f),
            CityBlade.Hammer => new(42,1.45f,115,36,1.05f),
            _ => new(MeleeAttack.Damage,MeleeAttack.Radius,MeleeAttack.SectorDegrees,
                WeaponRuntimeState.MeleeCost,WeaponRuntimeState.MeleeInterval)
        };
    }
}
