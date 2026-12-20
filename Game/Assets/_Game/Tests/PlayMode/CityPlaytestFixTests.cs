using System.IO;
using Game.Actors;
using Game.Combat;
using Game.StreetMap;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    public sealed class CityPlaytestFixTests
    {
        private GameObject root; private bool active;
        private CityStreetDrum drum;
        [SetUp] public void Make()
        {
            root=new GameObject("playtest fixtures");root.transform.position=new Vector3(402,501);
            var barrel=new GameObject("street barrel");barrel.transform.SetParent(root.transform,false);
            barrel.layer=LayerMask.NameToLayer("World");barrel.AddComponent<BoxCollider2D>();
            drum=barrel.AddComponent<CityStreetDrum>();active=true;drum.Bind(()=>active,null);
        }
        [TearDown] public void Clean(){Object.DestroyImmediate(root);}
        private DamageReceiver Actor(CombatFaction faction,float x)
        {
            var a=new GameObject(faction.ToString());a.SetActive(false);a.transform.SetParent(root.transform,false);
            a.transform.localPosition=Vector3.right*x;a.AddComponent<ActorIdentity>().SetFaction(faction);
            a.AddComponent<BoxCollider2D>();a.AddComponent<CircleCollider2D>();
            var h=a.AddComponent<DamageReceiver>();h.Configure(100,0,0);a.SetActive(true);return h;
        }
        [Test] public void TouchIsSafe_HitWarnsOnce_PlayerCanStepAway()
        {
            var player=Actor(CombatFaction.Player,.3f);var zombie=Actor(CombatFaction.Enemy,-1);
            Physics2D.SyncTransforms();drum.Step(2);Assert.IsFalse(drum.Armed);Assert.AreEqual(100,player.Health);
            var swing=player.gameObject.AddComponent<MeleeAttack>();
            swing.Swing(player.transform.position,Vector2.left,player.GetComponent<ActorIdentity>().ActorId,CombatFaction.Player,LayerMask.GetMask("World"),1,15);
            Assert.AreEqual(1,swing.LastSwingTargetCount);Assert.IsTrue(drum.Armed);
            drum.Step(.3f);Assert.AreEqual(100,player.Health);Assert.AreEqual(100,zombie.Health);drum.Arm();
            player.transform.localPosition=Vector3.right*3;Physics2D.SyncTransforms();drum.Step(.61f);drum.Step(1);
            Assert.AreEqual(100,player.Health);Assert.AreEqual(95,zombie.Health);Assert.AreEqual(1,drum.Blasts);
        }
        [Test] public void LandingTriggers_EnemiesTakeQuarter_WithNoDuplicateColliderHits()
        {
            var p=Actor(CombatFaction.Player,1);var z=Actor(CombatFaction.Enemy,-1);
            Physics2D.SyncTransforms();CityStreetDrum.Landing(drum.transform.position,.6f);Assert.True(drum.Armed);
            drum.Step(1.2f);Assert.AreEqual(80,p.Health);Assert.AreEqual(95,z.Health);drum.Arm();Assert.False(drum.Armed);
        }
        [UnityEngine.TestTools.UnityTest] public System.Collections.IEnumerator EnemyProjectileHittingTheBarrelStartsFuse()
        {
            var g=new GameObject("Enemy projectile");g.transform.SetParent(root.transform,false);
            var shot=g.AddComponent<Projectile>();bool hit=false;
            var p=Actor(CombatFaction.Player,1.1f);Physics2D.SyncTransforms();
            shot.Launch(new ProjectileSpawnRequest((Vector2)drum.transform.position+Vector2.left*1.1f,Vector2.right,18f,1f,.08f,
                LayerMask.GetMask("World"),20,CombatFaction.Enemy,new DamagePacket(20,8)),_=>hit=true);
            for(int i=0;i<8&&!hit;i++)yield return new WaitForFixedUpdate();
            Assert.True(hit);Assert.True(drum.Armed);Assert.AreEqual(100,p.Health);
        }
        [Test] public void EndingRoomCancelsPendingDamageAndFurtherActivations()
        {
            var p=Actor(CombatFaction.Player,1);Physics2D.SyncTransforms();drum.Arm();drum.Step(.2f);active=false;
            drum.Step(2);drum.Arm();Assert.False(drum.Armed);Assert.AreEqual(100,p.Health);Assert.AreEqual(0,drum.Blasts);
        }
        [Test] public void DeparturePanoramaPlacesTheRealCityHeroOnTheStreet()
        {
            var strip=new CityTravelStrip();
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../TestResults/city-departure-polish"));
            Directory.CreateDirectory(folder);
            try
            {
                var road=strip.Draw(1,.62f);
                Assert.AreEqual(CityDeparturePanorama.Width,road.width);
                Assert.AreEqual(CityDeparturePanorama.Height,road.height);
                Assert.AreEqual(FilterMode.Point,road.filterMode);
                var driving=road.EncodeToPNG();
                var stopping=strip.Draw(2,.31f).EncodeToPNG();
                var emerging=strip.Draw(2,.63f).EncodeToPNG();
                var standing=strip.Draw(2,1);
                Assert.AreSame(road,standing);
                var scene=standing.GetPixels32();
                var hero=CityFigure.DepartureHero(0,0);
                const int left=231, foot=36;
                int opaque=0;
                for(int y=0;y<48;y++)
                for(int x=0;x<32;x++)
                    if(hero[y*32+x].a==255){
                        opaque++;
                        Assert.AreEqual(hero[y*32+x],scene[(foot+y-1)*standing.width+left+x]);
                    }
                Assert.Greater(opaque,650);
                File.WriteAllBytes(Path.Combine(folder,"01-city-panorama.png"),driving);
                File.WriteAllBytes(Path.Combine(folder,"02-stop.png"),stopping);
                File.WriteAllBytes(Path.Combine(folder,"03-disembark.png"),emerging);
                File.WriteAllBytes(Path.Combine(folder,"04-hero-on-road.png"),standing.EncodeToPNG());
            }
            finally{strip.Dispose();}
        }

        [Test] public void TripAndReturnAreAnimatedInOneReusedTexture()
        {
            var strip=new CityTravelStrip();
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../TestResults/city-playtest-01"));
            Directory.CreateDirectory(folder);
            try{
                foreach(var phase in new[]{1,2,3}){
                    var tex=strip.Draw(phase,phase==3?.27f:.1f);var a=tex.EncodeToPNG();
                    var b=strip.Draw(phase,phase==3?.97f:.8f);Assert.AreSame(tex,b);var end=b.EncodeToPNG();
                    Assert.AreNotEqual(System.Convert.ToBase64String(a),System.Convert.ToBase64String(end));
                    File.WriteAllBytes(Path.Combine(folder,"scene-"+phase+"-early.png"),a);
                    File.WriteAllBytes(Path.Combine(folder,"scene-"+phase+"-late.png"),end);
                }
            }finally{strip.Dispose();}
        }
    }
}
