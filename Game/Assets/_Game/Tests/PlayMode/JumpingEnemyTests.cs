using System.Collections;
using Game.Actors;
using Game.AI;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Game.Tests
{
    public sealed class JumpingEnemyTests
    {
        private GameObject hero,foe,root,wall;
        private JumpingEnemy enemy;
        private DamageReceiver health;
        private JumpingEnemyDefinition definition;
        private TargetRegistry registry;
        private readonly Vector2 origin=new Vector2(9000,9000);
        private void Setup(float protection=0)
        {
            root=new GameObject("Jump registry");registry=root.AddComponent<TargetRegistry>();
            hero=new GameObject("Jump target");hero.SetActive(false);hero.transform.position=origin+Vector2.right*3;
            hero.AddComponent<CircleCollider2D>().radius=.4f;hero.AddComponent<BoxCollider2D>().size=Vector2.one*.6f;
            hero.AddComponent<ActorIdentity>();health=hero.AddComponent<DamageReceiver>();health.Configure(1000,0,protection);hero.SetActive(true);
            foe=new GameObject("Test jumper");foe.SetActive(false);foe.transform.position=origin;
            var body=foe.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
            foe.AddComponent<CircleCollider2D>().radius=.4f;
            var identity=foe.AddComponent<ActorIdentity>();JsonUtility.FromJsonOverwrite("{\"faction\":2}",identity);
            foe.AddComponent<DamageReceiver>().Configure(30,0,0);foe.AddComponent<EnemyPerception>().Configure(8,11,2,~0);
            definition=ScriptableObject.CreateInstance<JumpingEnemyDefinition>();
            enemy=foe.AddComponent<JumpingEnemy>();enemy.Configure(definition,~0,~0);enemy.Initialize(registry,hero.transform);foe.SetActive(true);Physics2D.SyncTransforms();
        }
        private IEnumerator Until(JumpingEnemy.AttackPhase phase)
        {
            float deadline=Time.realtimeSinceStartup+4;
            while(enemy.Phase!=phase){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return new WaitForFixedUpdate();}
            if (phase == JumpingEnemy.AttackPhase.Recovery) { yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); }
        }
        [UnityTest] public IEnumerator LandingPreviewMatchesConfiguredEdgeAndCollider()
        {
            Setup();
            var skin = foe.AddComponent<SpriteRenderer>();
            skin.sprite = CityActorArt.Solid;
            definition.LandingSide = 2;
            yield return Until(JumpingEnemy.AttackPhase.Windup);
            var marker = foe.transform.Find("Landing area").GetComponent<SpriteRenderer>();
            Assert.That(marker.bounds.size.x, Is.EqualTo(2).Within(.01f));
            var center = marker.transform.position;
            hero.transform.position = center + Vector3.up * 1.3f;
            Physics2D.SyncTransforms();
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            Assert.That(Vector2.Distance(center,foe.transform.position),Is.LessThan(.05f));
            Assert.That(health.Health,Is.EqualTo(990));
            Assert.That(marker.enabled,Is.False);
        }
        [UnityTest] public IEnumerator OneDashHitsMultipleCollidersOnlyOnceAndRecovers()
        {
            Setup();int hits=0;health.DamageApplied+=_=>hits++;
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            Assert.That(health.Health,Is.EqualTo(990));Assert.That(hits,Is.EqualTo(1));
            Assert.That(Vector2.Distance(foe.transform.position,origin),Is.LessThanOrEqualTo(3.85f));
            yield return new WaitForSeconds(.5f);Assert.That(enemy.Phase,Is.EqualTo(JumpingEnemy.AttackPhase.Recovery));Assert.That(hits,Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator LockedDirectionAllowsDodgeAndPauseFreezesWindup()
        {
            Setup();yield return Until(JumpingEnemy.AttackPhase.Windup);var direction=enemy.DashDirection;
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.15f);Assert.That(enemy.Phase,Is.EqualTo(JumpingEnemy.AttackPhase.Windup));Time.timeScale=1;
            hero.transform.position=origin+new Vector2(3,3);Physics2D.SyncTransforms();
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            Assert.That(enemy.DashDirection,Is.EqualTo(direction));Assert.That(health.Health,Is.EqualTo(1000));
            Assert.That(foe.transform.position.y,Is.EqualTo(origin.y).Within(.05f));
        }
        [UnityTest] public IEnumerator WallAddedAfterLockStopsBodyAndDamageBehindWall()
        {
            Setup();yield return Until(JumpingEnemy.AttackPhase.Windup);
            wall=new GameObject("Jump wall");wall.transform.position=origin+Vector2.right*1.5f;wall.AddComponent<BoxCollider2D>().size=new Vector2(.2f,5);Physics2D.SyncTransforms();
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            Assert.That(foe.transform.position.x,Is.LessThan(origin.x+1.05f));Assert.That(health.Health,Is.EqualTo(1000));
        }
        [UnityTest] public IEnumerator DisableReinitializeAndDeathClearAttackAndRegistry()
        {
            Setup();yield return Until(JumpingEnemy.AttackPhase.Dash);int deaths=0;enemy.Died+=()=>deaths++;
            foe.SetActive(false);Assert.That(registry.Count,Is.Zero);Assert.That(deaths,Is.Zero);
            foe.SetActive(true);Assert.That(enemy.Phase,Is.EqualTo(JumpingEnemy.AttackPhase.Idle));Assert.That(registry.Count,Is.EqualTo(1));
            enemy.Initialize(registry,hero.transform);Assert.That(enemy.DashDirection,Is.EqualTo(Vector2.zero));
            yield return Until(JumpingEnemy.AttackPhase.Windup);
            foe.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,100));
            Assert.That(deaths,Is.EqualTo(1));Assert.That(registry.Count,Is.Zero);Assert.That(enemy.Phase,Is.EqualTo(JumpingEnemy.AttackPhase.Dead));
            foe.SetActive(false);foe.SetActive(true);yield return new WaitForSeconds(.7f);
            Assert.That(deaths,Is.EqualTo(1));Assert.That(health.Health,Is.EqualTo(1000));Assert.That(registry.Count,Is.Zero);
        }
        [UnityTest] public IEnumerator SharedRegistrySelectsJumperAndPurgesDestroyedUnityTarget()
        {
            Setup();var selector=root.AddComponent<AutoAimSelector>();selector.Configure(registry);
            Assert.That(selector.Select(origin,10,-1),Is.SameAs(enemy));
            registry.enabled=false;Assert.That(selector.CurrentTarget,Is.Null);registry.enabled=true;
            Assert.That(registry.Count,Is.EqualTo(1));Assert.That(selector.Select(origin,10,-1),Is.SameAs(enemy));
            Object.DestroyImmediate(foe);Assert.That(registry.Count,Is.Zero);Assert.That(selector.CurrentTarget,Is.Null);
            yield return null;
        }
        [UnityTest] public IEnumerator TargetDisableCancelsPreparation()
        {
            Setup();health.ApplyDamage(new DamagePacket(-1,1)); // no immunity in this fixture; count is measured directly.
            yield return Until(JumpingEnemy.AttackPhase.Windup);hero.SetActive(false);
            yield return new WaitForFixedUpdate();Assert.That(enemy.Phase,Is.EqualTo(JumpingEnemy.AttackPhase.Idle));
            hero.SetActive(true);yield return Until(JumpingEnemy.AttackPhase.Windup);Assert.That(health.Health,Is.EqualTo(999));
        }
        [UnityTest] public IEnumerator ProtectedLandingDoesNotBypassInvulnerability()
        {
            Setup(2f);hero.transform.position=origin+Vector2.right;Physics2D.SyncTransforms();health.ApplyDamage(new DamagePacket(-1,1));
            yield return Until(JumpingEnemy.AttackPhase.Recovery);Assert.That(health.Health,Is.EqualTo(999));
        }
        [UnityTest] public IEnumerator DeathDuringDashStopsMotionAndEmitsOnce()
        {
            Setup();yield return Until(JumpingEnemy.AttackPhase.Dash);int deaths=0;enemy.Died+=()=>deaths++;
            foe.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,100));var position=foe.transform.position;
            yield return new WaitForSeconds(.5f);Assert.That(foe.transform.position,Is.EqualTo(position));Assert.That(deaths,Is.EqualTo(1));Assert.That(registry.Count,Is.Zero);
        }
        [UnityTest] public IEnumerator LandingCoversAllNineCellCentersWithOneDamageEach()
        {
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
            {
                Setup();yield return Until(JumpingEnemy.AttackPhase.Windup);
                hero.transform.position=origin+new Vector2(3.6f+x,y);Physics2D.SyncTransforms();
                yield return Until(JumpingEnemy.AttackPhase.Recovery);
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                Assert.That(health.Health,Is.EqualTo(990),"Cell "+x+","+y);
                yield return Cleanup();
            }
        }
        [UnityTest] public IEnumerator JumpPassesStationaryHeroWithoutDamageOrPushUntilLanding()
        {
            Setup();hero.SetActive(false);
            var body=hero.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
            var input=hero.AddComponent<MovementTestInput>();
            var motor=hero.AddComponent<ActorMotor2D>();motor.Configure(input);hero.SetActive(true);
            enemy.Initialize(registry,hero.transform);
            yield return Until(JumpingEnemy.AttackPhase.Dash);
            var position=hero.transform.position;
            while(enemy.Phase==JumpingEnemy.AttackPhase.Dash)
            {
                Assert.That(health.Health,Is.EqualTo(1000));Assert.That(motor.IsKnockedBack,Is.False);
                Assert.That(Vector2.Distance(position,hero.transform.position),Is.LessThan(.03f));
                yield return new WaitForFixedUpdate();
            }
            Assert.That(foe.transform.position.x,Is.GreaterThan(position.x));
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Assert.That(health.Health,Is.EqualTo(990));Assert.That(motor.IsKnockedBack,Is.True);
        }

        [UnityTest] public IEnumerator CityJump_CircleCenterBoundaryAndSingleDamage([Values(0f,1.49f,1.51f)] float distance)
        {
            Setup();
            enemy.EnableCityJump();
            int hits=0;
            health.DamageApplied+=_=>hits++;
            yield return Until(JumpingEnemy.AttackPhase.Windup);
            var point=enemy.LandingPoint;
            hero.transform.position=point+new Vector2(.8f,.6f)*distance;
            Physics2D.SyncTransforms();
            yield return Until(JumpingEnemy.AttackPhase.Dash);
            Assert.AreEqual(0,hits);
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(distance<=1.5f?1:0,hits);
            Assert.IsFalse(foe.transform.Find("Landing area").GetComponent<SpriteRenderer>().enabled);
            yield return new WaitForSeconds(.3f);
            Assert.AreNotEqual(JumpingEnemy.AttackPhase.Recovery,enemy.Phase);
        }

        [UnityTest] public IEnumerator CityJump_TwoWaitAndDeathReleasesWarning()
        {
            Setup();
            enemy.EnableCityJump();
            var other=Object.Instantiate(foe,origin+Vector2.up*1.5f,Quaternion.identity,root.transform);
            var second=other.GetComponent<JumpingEnemy>();
            second.EnableCityJump();
            second.Initialize(registry,hero.transform);
            yield return new WaitForFixedUpdate();
            var first=enemy.Phase==JumpingEnemy.AttackPhase.Windup?enemy:second;
            var waiting=first==enemy?second:enemy;
            Assert.AreEqual(JumpingEnemy.AttackPhase.Windup,first.Phase);
            Assert.AreNotEqual(first.Phase,waiting.Phase);
            var marker=first.transform.Find("Landing area").GetComponent<SpriteRenderer>();
            first.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,500));
            Assert.IsFalse(marker.enabled);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(JumpingEnemy.AttackPhase.Windup,waiting.Phase);
        }

        [UnityTest] public IEnumerator CityJump_WallClipsLandingAndBlocksImpact()
        {
            Setup();
            enemy.EnableCityJump();
            yield return Until(JumpingEnemy.AttackPhase.Windup);
            wall=new GameObject("CITY door");
            wall.transform.position=origin+Vector2.right*2;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.2f,4);
            Physics2D.SyncTransforms();
            yield return Until(JumpingEnemy.AttackPhase.Recovery);
            Assert.Less(foe.transform.position.x,origin.x+1.6f);
            Assert.AreEqual(1000,health.Health);
        }

        [UnityTest] public IEnumerator CityArsenal_ArmorStunAndToxicTicks()
        {
            Setup();
            var target=foe.GetComponent<DamageReceiver>();
            var melee=hero.AddComponent<MeleeAttack>();
            melee.Swing(origin+Vector2.right,Vector2.left,-7,CombatFaction.Player,~0,17,5,2,115,.55f);
            Assert.AreEqual(25,target.Health);
            Assert.IsTrue(foe.GetComponent<EnemyPerception>().Stunned);
            var armored=root.AddComponent<DamageReceiver>();
            armored.ApplyDamage(new DamagePacket(-7,10,DamageType.Piercing));
            Assert.AreEqual(15,armored.Armor);
            target.ApplyDamage(new DamagePacket(-7,8,DamageType.Toxic));
            Assert.AreEqual(17,target.Health);
            yield return new WaitForSeconds(3.1f);
            Assert.AreEqual(7,target.Health);
            Assert.IsFalse(foe.GetComponent<EnemyPerception>().Stunned);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(foe!=null)Object.Destroy(foe);if(hero!=null)Object.Destroy(hero);if(root!=null)Object.Destroy(root);if(wall!=null)Object.Destroy(wall);if(definition!=null)Object.Destroy(definition);yield return null;
        }
    }
}
