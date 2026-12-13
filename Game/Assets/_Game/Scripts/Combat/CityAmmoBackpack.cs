using System;

namespace Game.Combat
{
    internal sealed class CityAmmoBackpack
    {
        // 360 volume units fit one 8-, 18-, or 6-round ammo pack exactly.
        private const int PackVolume = 360;
        private const int Capacity = 4 * PackVolume;
        private readonly int[] rounds = new int[6];

        internal static int PackSize(CityFirearm family) => family switch
        {
            CityFirearm.SubmachineGun => 18,
            CityFirearm.Carbine or CityFirearm.Shotgun => 6,
            CityFirearm.Rifle => 30,
            CityFirearm.Bow => 1,
            _ => 8
        };

        private static int Volume(CityFirearm family) => PackVolume / PackSize(family);
        private int UsedVolume
        {
            get
            {
                int total=0;
                for(int i=0;i<rounds.Length;i++) total+=rounds[i]*Volume((CityFirearm)i);
                return total;
            }
        }

        internal float Packs => (float)UsedVolume / PackVolume;
        internal int Count(CityFirearm family) => rounds[(int)family];

        internal int Store(CityFirearm family, int offered)
        {
            int accepted = Math.Min(Math.Max(0,offered), (Capacity - UsedVolume) / Volume(family));
            rounds[(int)family] += accepted;
            return accepted;
        }

        internal int Take(CityFirearm family, Func<int, int> addReserve)
        {
            int index = (int)family;
            if (rounds[index] == 0) return 0;
            int accepted = addReserve(rounds[index]);
            rounds[index] -= accepted;
            return accepted;
        }

        internal void Clear() => Array.Clear(rounds, 0, rounds.Length);
    }
}
