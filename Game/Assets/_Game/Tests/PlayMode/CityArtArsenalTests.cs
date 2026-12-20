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
                    var figure=hero.GetComponent<Game.UI.CityCombatFigure>();
                    if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    {
                        for(int d=7;d>=0;d--)
                        {
                            controller.DiagnosticAim=(Vector2)(Quaternion.Euler(0,0,d*45)*Vector3.right);
                            yield return null;
                            figure.ApplyPoseNow();
                            Assert.Greater(Vector2.Dot(controller.DiagnosticAim.Value,figure.Hands.Aim),.999f);
                            AssertGripPixels(figure.Tool,figure.Hands.MainHand,id,tier,d);
                            if(figure.Hands.HasSupport)AssertGripPixels(figure.Tool,figure.Hands.SupportHand,id,tier,d);
                        }
                        controller.DiagnosticAim=null;
                    }
                    CaptureCity(hero.transform.position+Vector3.up*.2f,"tier-"+id+"-"+tier,1.35f,512);
                }
            }
        }

        // Sample actual Unity texture alpha through both world transforms.
        private static void AssertGripPixels(SpriteRenderer item,SpriteRenderer hand,int id,CityTier tier,int d)
        {
            Color32[] Read(SpriteRenderer r)
            {
                var tex=r.sprite.texture;
                var rt=RenderTexture.GetTemporary(tex.width,tex.height,0,RenderTextureFormat.ARGB32);
                var old=RenderTexture.active;
                var copy=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false);
                try
                {
                    Graphics.Blit(tex,rt);
                    RenderTexture.active=rt;
                    copy.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
                    return copy.GetPixels32();
                }
                finally
                {
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.Destroy(copy);
                }
            }
            var h=Read(hand);
            var w=Read(item);
            int hits=0, width=item.sprite.texture.width;
            for(int j=0;j<h.Length;j++)
            {
                if(h[j].a<128)continue;
                int n=hand.sprite.texture.width;
                Vector2 v=(new Vector2(j%n+.5f,j/n+.5f)-hand.sprite.pivot)/hand.sprite.pixelsPerUnit;
                if(hand.flipX)v.x=-v.x;
                if(hand.flipY)v.y=-v.y;
                Vector2 local=item.transform.InverseTransformPoint(hand.transform.TransformPoint(v));
                if(item.flipX)local.x=-local.x;
                if(item.flipY)local.y=-local.y;
                var pixel=Vector2Int.FloorToInt(local*item.sprite.pixelsPerUnit+item.sprite.pivot);
                if(pixel.x>=0 && pixel.y>=0 && pixel.x<width && pixel.y<item.sprite.texture.height
                    && w[pixel.y*width+pixel.x].a>=128)hits++;
            }
            Assert.That(hits,Is.GreaterThanOrEqualTo(12),$"Missing grip {id}/{tier} direction {d} {hand.name}");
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
