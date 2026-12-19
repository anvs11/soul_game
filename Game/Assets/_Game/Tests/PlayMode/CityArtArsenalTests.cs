using System.Collections;
using Game.Combat;
using Game.StreetMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
        [UnityTest]
        public IEnumerator CityEvolution_TicksKeepDirectHitProtection()
        {
            var target=new GameObject("CITY status test");
            try
            {
                target.SetActive(false);
                var receiver=target.AddComponent<Game.Actors.DamageReceiver>();
                receiver.Configure(100,0,10);
                target.SetActive(true);
                var hit=new DamagePacket(1,10,DamageType.Fire);
                Assert.IsTrue(receiver.ApplyDamage(hit).Applied);
                yield return new WaitForSeconds(1.85f);
                Assert.AreEqual(84f,receiver.Health);
                Assert.IsFalse(receiver.ApplyDamage(hit).Applied);
            }
            finally {Object.Destroy(target);}
        }

        [UnityTest]
        public IEnumerator CityEvolution_StatusVisualLifecycle()
        {
            const float protection = 3f;
            var target = new GameObject("CITY status test");
            try
            {
                target.SetActive(false);
                var receiver = target.AddComponent<Game.Actors.DamageReceiver>();
                receiver.Configure(100, 0, protection);
                target.SetActive(true);
                var hit = new DamagePacket(1, 10, DamageType.Fire);
                double start = Time.timeAsDouble;
                Assert.IsTrue(receiver.ApplyDamage(hit).Applied);
                var status = target.transform.Find("CITY Status");
                Assert.IsNotNull(status);
                var glow = status.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(glow);
                Assert.IsTrue(glow.enabled);
                Assert.IsNotNull(glow.sprite);
                Assert.AreEqual(12, glow.sortingOrder);

                target.transform.localScale = new Vector3(1.5f, 2f, 1f);
                yield return null; // Allow LateUpdate to compensate both axes.
                Assert.AreEqual(1f, glow.transform.lossyScale.x, .01f);
                Assert.AreEqual(1f, glow.transform.lossyScale.y, .01f);

                // Three ticks at 0.56 s, independent of direct hit protection.
                while (glow.enabled && Time.timeAsDouble < start + 3 * .56 + .5)
                    yield return null;
                Assert.IsFalse(glow.enabled);
                Assert.AreEqual(84f, receiver.Health);
                Assert.IsFalse(receiver.ApplyDamage(hit).Applied);
                Assert.IsFalse(glow.enabled);
                while (Time.timeAsDouble < start + protection) yield return null;
                Assert.IsTrue(receiver.ApplyDamage(hit).Applied);
                Assert.AreEqual(74f, receiver.Health);
                Assert.IsTrue(glow.enabled);
                Assert.IsNotNull(glow.sprite);
            }
            finally { Object.Destroy(target); }
        }

        [UnityTest]
        public IEnumerator CityEvolution_Equipment()
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var hero=Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var controller=hero.GetComponent<WeaponController>();
            var input=SetSewerTestInput(hero);
            input.Move=Vector2.right;
            yield return null;
            input.Move=Vector2.zero;
            for(int id=0;id<9;id++)
            {
                var sprites=new System.Collections.Generic.HashSet<Sprite>();
                foreach(CityTier tier in System.Enum.GetValues(typeof(CityTier)))
                {
                    controller.Loadout=new CityLoadout(_=>tier);
                    if(id<3)controller.SetBlade((CityBlade)id);
                    else controller.EquipCityFirearm((CityFirearm)(id-3),false,1,6);
                    controller.State.RestoreForEncounter(1,6,100,id<3);
                    yield return null;
                    yield return null;
                    Assert.AreEqual((CityFamily)id,controller.ActiveFamily);
                    Assert.IsTrue(sprites.Add(Game.UI.CityIcons.Get(controller.Icon,tier)));
                    Assert.AreEqual(new CityStats((CityFamily)id,tier).Capacity,controller.Effective.Capacity);
                    CaptureCity(hero.transform.position+Vector3.up*.2f,"tier-"+id+"-"+tier,1.35f,512);
                }
            }
        }

        [UnityTest]
        public IEnumerator CityArt_Hands()
        {
            yield return StartVisualPreview("Арсенал и прыгун");
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var hero=map.Player;
            var input=SetSewerTestInput(hero);
            var controller=hero.GetComponent<WeaponController>();
            float old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.05f;
                for(int id=0;id<9;id++)
                {
                    bool blade=id<3;
                    if(blade)controller.SetBlade((CityBlade)id);
                    else controller.EquipCityFirearm((CityFirearm)(id-3),false,1,6);
                    controller.State.RestoreForEncounter(1,6,100,blade);
                    input.Move=Vector2.right;
                    yield return null;
                    input.Move=Vector2.zero;
                    for(int i=0;i<50;i++)
                    {
                        input.Attack=i>=3 && i<(id==8?23:id==1?15:5);
                        yield return null;
                        CaptureCity(hero.transform.position+Vector3.up*.2f,"item-"+id+"-"+i.ToString("D2"),1.85f,640);
                    }
                    Assert.That(controller.State.IsMelee,Is.EqualTo(blade));
                    if(!blade) Assert.That(controller.State.Magazine+controller.State.ReserveAmmo,Is.EqualTo(6));
                }
            }
            finally {input.Attack=false;Time.captureDeltaTime=old;}
        }
    }
}
