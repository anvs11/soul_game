using System;

namespace Game.Combat
{
    internal enum CityFamily { Knife, Katana, Hammer, Pistol, SubmachineGun, Carbine, Rifle, Shotgun, Bow }
    internal enum CityTier { I, II, A, B }

    internal sealed class CityLoadout
    {
        private readonly CityTier[] choices=new CityTier[9];
        internal CityLoadout(Func<CityFamily,CityTier> read=null)
        {
            if(read!=null)for(int i=0;i<choices.Length;i++)choices[i]=read((CityFamily)i);
        }
        internal CityTier this[CityFamily family]=>choices[(int)family];
    }

    internal readonly struct CityStats
    {
        internal readonly float Damage,Interval,Reload,Spread,Cost,Finish,FinishInterval,Charge,Stun,Window;
        internal readonly int Capacity,Reserve;
        internal readonly CityModule Module;
        internal static CityFamily Of(CityFirearm family)=>(CityFamily)(3+(int)family);
        internal CityStats(CityFamily family,CityTier tier,CityModule module=CityModule.Standard,bool city=false)
        {
            this=default;
            bool upgraded=tier!=CityTier.I,a=tier==CityTier.A,b=tier==CityTier.B;
            bool handling=module==CityModule.Handling;
            Module=handling ? (family is CityFamily.Katana or CityFamily.Hammer or CityFamily.Rifle or CityFamily.Shotgun or CityFamily.Bow?module:CityModule.Standard)
                : (int)family>=3?module:CityModule.Standard;
            switch(family)
            {
                case CityFamily.Knife:
                    Damage=b?18:15; Interval=upgraded?.40f:.45f; Cost=a?10:12; break;
                case CityFamily.Katana:
                    Damage=13; Finish=b?32:26; Cost=16; Window=upgraded?.9f:.75f;
                    Interval=(a?.19f:.22f)*(handling?.8f:1);
                    FinishInterval=(a?.43f:.48f)*(handling?.8f:1);break;
                case CityFamily.Hammer:
                    Damage=b?50:42; Interval=1.05f; Cost=36; Charge=upgraded?.32f:.36f;
                    Stun=handling?.85f:a?.75f:.55f;break;
                case CityFamily.Pistol:
                    Damage=(city?12:10)+(a?2:0); Interval=city?(b?.24f:.3f):(b?.2f:.25f);
                    Reload=upgraded?.9f:1; Capacity=city?10:8; Reserve=16;break;
                case CityFamily.SubmachineGun:
                    Damage=b?9:8; Interval=b?.13f:.11f; Capacity=a?24:18; Reserve=24;
                    Reload=upgraded?1.15f:1.25f;break;
                case CityFamily.Carbine:
                    Damage=a?26:23; Interval=b?.4f:.48f; Capacity=6; Reserve=12;
                    Reload=upgraded?1.25f:1.4f;break;
                case CityFamily.Rifle:
                    Damage=b?12:10; Interval=b?.17f:.14f; Capacity=a?36:30; Reserve=15;
                    Reload=upgraded?1.5f:1.65f; Spread=(b?2:4)*(handling?.38f:1);break;
                case CityFamily.Shotgun:
                    Damage=7; Interval=.85f; Capacity=a?8:6; Reserve=6;
                    Reload=upgraded?1.45f:1.6f; Spread=(b?5:7)*(handling?4f/7:1);break;
                case CityFamily.Bow:
                    Damage=12; Finish=(b?42:36)+(handling?9:0); Interval=.25f;
                    Capacity=1; Reserve=5; Reload=.38f; Charge=a?.6f:upgraded?.75f:.85f;break;
                default:throw new ArgumentOutOfRangeException(nameof(family));
            }
        }
        internal float Direct(float charge=0)=> (Damage+(Finish-Damage)*charge)*(Module==CityModule.Toxic?.8f:1);
    }
}
