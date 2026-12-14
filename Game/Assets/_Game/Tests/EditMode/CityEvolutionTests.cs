using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CityEvolutionTests
    {
        [Test]
        public void Matrix()
        {
            float[] baseline={15,13,42,10,8,23,10,7,12};
            float[] intervals={.4f,.22f,1.05f,.25f,.11f,.48f,.14f,.85f,.25f};
            float[] reload={0,0,0,.9f,1.15f,1.25f,1.5f,1.45f,.38f};
            foreach(CityFamily id in Enum.GetValues(typeof(CityFamily)))
            {
                var one=new CityStats(id,CityTier.I);
                var two=new CityStats(id,CityTier.II);
                Assert.AreEqual(baseline[(int)id],one.Damage);
                Assert.AreEqual(intervals[(int)id],two.Interval);
                Assert.AreEqual(reload[(int)id],two.Reload);
                foreach(CityTier tier in Enum.GetValues(typeof(CityTier)))
                {
                    var value=new CityStats(id,tier);
                    var toxin=new CityStats(id,tier,CityModule.Toxic);
                    Assert.AreEqual(value.Damage*((int)id>=3?.8f:1),toxin.Direct(),.001f);
                    Assert.Greater(value.Interval,0);
                }
            }
            CityStats A(CityFamily f)=>new(f,CityTier.A);
            CityStats B(CityFamily f)=>new(f,CityTier.B);
            Assert.AreEqual(10,A(CityFamily.Knife).Cost);
            Assert.AreEqual(18,B(CityFamily.Knife).Damage);
            Assert.AreEqual(.43f,A(CityFamily.Katana).FinishInterval);
            Assert.AreEqual(32,B(CityFamily.Katana).Finish);
            Assert.AreEqual(.75f,A(CityFamily.Hammer).Stun);
            Assert.AreEqual(50,B(CityFamily.Hammer).Damage);
            Assert.AreEqual(12,A(CityFamily.Pistol).Damage);
            Assert.AreEqual(.2f,B(CityFamily.Pistol).Interval);
            Assert.AreEqual(14,new CityStats(CityFamily.Pistol,CityTier.A,city:true).Damage);
            Assert.AreEqual(.24f,new CityStats(CityFamily.Pistol,CityTier.B,city:true).Interval);
            Assert.AreEqual(24,A(CityFamily.SubmachineGun).Capacity);
            Assert.AreEqual(9,B(CityFamily.SubmachineGun).Damage);
            Assert.AreEqual(26,A(CityFamily.Carbine).Damage);
            Assert.AreEqual(.4f,B(CityFamily.Carbine).Interval);
            Assert.AreEqual(36,A(CityFamily.Rifle).Capacity);
            Assert.AreEqual(2,B(CityFamily.Rifle).Spread);
            Assert.AreEqual(8,A(CityFamily.Shotgun).Capacity);
            Assert.AreEqual(5,B(CityFamily.Shotgun).Spread);
            Assert.AreEqual(.6f,A(CityFamily.Bow).Charge);
            Assert.AreEqual(42,B(CityFamily.Bow).Direct(1));
            Assert.AreEqual(51,new CityStats(CityFamily.Bow,CityTier.B,CityModule.Handling).Direct(1));
        }
    }
}
