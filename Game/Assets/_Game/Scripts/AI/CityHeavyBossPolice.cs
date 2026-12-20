using Game.Combat;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private readonly CityShieldGuard[] guards = new CityShieldGuard[CityBossTuning.MaxSummons];
        private readonly SpriteRenderer[] guns = new SpriteRenderer[2];
        private readonly OfficerRig.Shot[] policeShots=new OfficerRig.Shot[2];
        private int summoned;
        internal int Reinforcements => summoned + ratsCalled;
        internal float SpinDegrees { get; private set; }
        internal int Flocks { get; private set; }
        internal int RocketCount { get; private set; }

        private void Summon(int total)
        {
            saluteUntil=clock+.46f;
            for (int i = 0; summoned < total && i < 48; i++)
            {
                var point = arenaCenter + new Vector2((i%8-3.5f)*3, (i%2==0?1:-1)*(9-i/8));
                if (!IsFree(point,.48f)) continue;
                var guard = CityShieldGuard.Spawn(transform.parent,point);
                BindSummonedEnemy(guard);
                guard.gameObject.SetActive(true);
                guards[summoned++] = guard;
            }
        }

        private void PoliceCycle(float dt)
        {
            if (phase == Phase.PoliceReload)
            {
                if (clock >= actionAt) Switch(Phase.Chase);
                return;
            }
            if (phase == Phase.Roll)
            {
                if (!contacted && HeroWithin(Body.position,1.3f))
                {
                    contacted = true;
                    if (HurtHero(20)) HeroMotor.BeginKnockback(aim,2);
                }
                if (clock < actionAt && Travel(aim,10*Mathf.Min(dt,actionAt-clock),dt) > .001f) return;
                if (Stage == 3) Summon(6);
                shotAt = clock;
                sequence = 0;
                SpinDegrees = 0;
                Switch(Stage == 3 ? Phase.Spin : Phase.StreetBurst,3);
            }
            bool spin = phase == Phase.Spin;
            if (spin) SpinDegrees = Mathf.Clamp(1080-(actionAt-clock)*360,0,1080);
            if (spin && clock >= actionAt) { ReloadPolice(); return; }
            if (clock < shotAt) return;
            Vector2 heading = spin ? Quaternion.Euler(0,0,SpinDegrees)*Vector2.right : FacingHero();
            for (int i=0;i<2;i++)
            {
                Vector2 origin = Body.position + Vector2.Perpendicular(heading)*(i==0?-.63f:.63f);
                Vector2 direction = spin ? heading : (HeroPosition-origin).normalized;
                var shot = new ProjectileSpawnRequest(origin,direction,7,4,.12f,World|(1<<HeroMotor.gameObject.layer),
                    ActorId,CombatFaction.Enemy,new DamagePacket(ActorId,15,protectionSecondsOverride:.1f));
                if(pool.TrySpawn(in shot))
                {
                    int arm=Mathf.Abs(heading.y)>.707f?(heading.y>0?1-i:i):(heading.x>=0?i:1-i);
                    policeShots[arm]=new OfficerRig.Shot { At=clock, Direction=direction, Fired=true };
                }
            }
            shotAt += spin ? .08f : .12f;
            if (!spin && ++sequence == CityBossTuning.Pairs) ReloadPolice();
        }

        private void ReloadPolice()
        {
            transitionAt = clock + CityBossTuning.TransitionGap;
            Switch(Phase.PoliceReload,CityBossTuning.PoliceReload);
        }

        private void DrawHeavy()
        {
            if (phase != Phase.Equip) DrawPair(Vector2.SignedAngle(Vector2.right,FacingHero()));
        }

        private void DrawPair(float angle)
        {
            var rotation = Quaternion.Euler(0,0,angle);
            for (int i=0;i<2;i++)
            {
                var gun = guns[i] ??= CreateMarker("Экипировка",Color.white);
                gun.sprite = Stage==2 ? CityActorArt.Get("motor",new Color32(133,155,177,255),
                    new[]{"..oooooo...........","oocwwwcoooooooooooo","occccffocccccccocoo","offffffoooooooooooo","offcfffoffffffffffo","oocccccoooooooooooo","..ooosso...........",".....oso..........."}) :
                    CityActorArt.Get("pod",new Color32(143,151,154,255),
                    new[]{"..ooooooooooo..","oocwccccccffoo.","ocfffsfffooroo.","ocfffsfffoorooo","ocfffsfffooroo.","ooffffffffffffo","..oooooooooooo."});
                gun.flipY=rotation.eulerAngles.z>90 && rotation.eulerAngles.z<270;
                gun.sortingOrder = 5;
                if(Stage==2 && i==1) { gun.enabled=false; continue; }
                gun.transform.rotation = rotation;
                ShowMarker(gun,Body.position+(Vector2)(rotation*new Vector2(.65f,(i==0?-1:1)*(Stage==2?.21f:.63f))),
                    Vector2.one*1.45f,Stage==3 ? new Color(1,.7f,.42f) : Color.white);
            }
        }

        private void ClearPolice()
        {
            officer?.Hide();
            System.Array.Clear(policeShots,0,policeShots.Length);
            foreach (var guard in guards)
                if (guard != null) { guard.gameObject.SetActive(false); Destroy(guard.gameObject); }
            foreach (var gun in guns) if (gun != null) gun.enabled = false;
        }
    }
}
