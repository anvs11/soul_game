using System.Collections.Generic;
using Game.Actors;
using Game.UI;
using Game.Combat;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private enum Phase { Chase, Windup, Roll, StreetBurst, Spin, PoliceReload, VineWindup, Surge, Flood, Core, Absorb, Ring, AcidRoll, IceVolley, FishVolley, Equip, Minigun, Reload, Rockets, Crows }

        private sealed class GroundEffect
        {
            public Vector2 Center;
            public SpriteRenderer Marker;
            public SpriteRenderer Payload;
            public Vector2 Origin;
            public float Start, Delay, Lifetime, Radius;
            public float BaseScale;
            public Color BaseColor;
            public bool Poison, Acid;
            public int Batch;
        }

        private readonly List<GroundEffect> ground = new();
        private readonly List<CityBossRat> rats = new();
        private readonly SpriteRenderer[] crows = new SpriteRenderer[7];
        private Phase phase;
        private Vector2 arenaCenter, aim, crowOrigin;
        private float clock, actionAt, shotAt, frostAt, nextGroundHit;
        private int milestones, sequence, strikes, ratsCalled;
        private bool contacted;
        private readonly bool[] alerts = new bool[3];
        private float transitionAt;
        internal int Stage => milestones + 1;
        internal int District => district;
        internal Vector2 PatchCenter(int index) => ground[index].Center;
        internal int Pending => IsDead ? 0 : Mathf.Max(0, (GetComponent<DamageReceiver>().Health <= CityBossTuning.Third ? 2 :
            GetComponent<DamageReceiver>().Health <= CityBossTuning.Second ? 1 : 0) - milestones);
        internal string ActionLabel => phase switch
        {
            Phase.Chase => clock < actionAt ? "Передышка" : "Поиск позиции",
            Phase.Windup => district == 0 ? "Разгон" : district == 2 ? "Замах" : strikes == 2 ? "Выпад" : "Оборот",
            Phase.Roll or Phase.AcidRoll => "Кувырок",
            Phase.Spin => "Вращение",
            Phase.StreetBurst => "Парная очередь",
            Phase.PoliceReload or Phase.Reload => "Перезарядка",
            Phase.IceVolley => "Ледяные колья",
            Phase.FishVolley => "Бросок рыбы",
            Phase.Equip => "К вертолёту",
            Phase.Minigun => "Миниган",
            Phase.Rockets => "Ракеты",
            Phase.Crows => "Налёт воронов",
            Phase.VineWindup => "Лозы",
            Phase.Surge => "Ускоренные броски",
            Phase.Flood => "Кислотный залп",
            Phase.Core => "Ядро ×1,5",
            Phase.Absorb => "Поглощение",
            _ => "Волна"
        };
        private void FinishSpecial(float recovery)
        {
            transitionAt = clock + CityBossTuning.TransitionGap;
            Switch(Phase.Chase, recovery);
        }
        private SpriteRenderer cue, frost, equipment, heldMelee;
        private DamageReceiver bossHealth;
        private Color baseColor;

        private void TickDistrictBoss(float dt)
        {
            if (bossHealth == null)
            {
                bossHealth = GetComponent<DamageReceiver>();
                baseColor = Skin.color;
                if (district == 2)
                {
                    crowOrigin = arenaCenter + Vector2.up * 8;
                    ShowCrowsAtWire();
                }
            }
            clock += dt;
            if (district == 3) TickVines();
            if (phase != Phase.Absorb) TickGround();
            if (district == 1 && milestones > 0) TickFrost();
            if (phase == Phase.Chase)
            {
                if (Pending > 0 && (clock < transitionAt || BeginMilestone())) return;
                if (district == 3) { AcidChase(dt); return; }
                float radius = district == 0 ? 8 : district == 1 ? 2.4f : 3.25f;
                if (ToHero.sqrMagnitude > radius * radius || CoverBlocksHero)
                {
                    float speed = district == 2 ? 2.25f * (1 + milestones * .10f) :
                        district == 1 ? 2.65f * (milestones == 2 ? 1.15f : 1f) : 2.2f;
                    Pursue(speed * dt, dt);
                    return;
                }
                if (clock < actionAt) return;
                PrepareAttack();
                return;
            }
            switch (phase)
            {
                case Phase.Windup:
                    if (clock >= actionAt) ResolveWindup();
                    break;
                case Phase.Roll:
                case Phase.Spin:
                case Phase.PoliceReload:
                case Phase.StreetBurst: PoliceCycle(dt); break;
                case Phase.IceVolley: IceVolley(); break;
                case Phase.FishVolley: FishVolley(); break;
                case Phase.Equip: Equip(dt); break;
                case Phase.Minigun: Minigun(); break;
                case Phase.Reload:
                    if (clock >= actionAt) StartMinigunBurst();
                    break;
                case Phase.Rockets: Rockets(); break;
                case Phase.Crows: FlyCrows(); break;
                default: AcidCycle(dt); break;
            }
        }

        private void PresentWarning()
        {
            if(cue==null || !cue.enabled || phase is not (Phase.Windup or Phase.Crows))return;
            bool line=phase==Phase.Crows || district==0 || district==1 && strikes==2;
            float duration=phase==Phase.Crows?1.65f:district==0?.7f:district==2?.85f:.45f;
            float progress=Mathf.Clamp01(1-(actionAt-clock)/duration);
            cue.sprite=CityCombatInk.Frame(line?CityMark.Lane:district==2?CityMark.Arc:CityMark.Disc,
                line?(int)(clock*12):Mathf.Min(3,(int)(progress*4)));
            cue.color=Color.Lerp(new Color(1,.54f,.22f,.53f),new Color(1,.24f,.13f,.91f),progress);
        }

        private void PrepareAttack()
        {
            aim = FacingHero();
            Warn(Body.position, district == 2 ? 3.25f : 2.5f);
            cue.sprite = CityActorArt.Sweep(district == 2);
            cue.transform.rotation = Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,aim));
            if (district == 0 || (district == 1 && strikes == 2))
            {
                float width = district == 0 ? .83f : .4f;
                float length = WallDistance(Body.position, aim, district == 0 ? CityBossTuning.PoliceRoll : 4, width);
                cue.sprite = CityActorArt.Solid;
                ShowMarker(cue, Body.position + aim * length/2, new Vector2(length,width*2), new Color(1,.6f,.2f,.45f));
            }
            Switch(Phase.Windup, district == 0 ? .7f : district == 2 ? .85f : .45f);
        }

        private void ShowHeldMelee()
        {
            if (district == 0) return;
            heldMelee ??= CreateMarker(district == 1 ? "Замороженный марлин" : "Лопасть вертолёта", Color.white);
            heldMelee.sprite = district == 1 ? CityActorArt.Marlin : CityActorArt.Blade;
            heldMelee.sortingOrder = Skin.sortingOrder + 1;
            bool usingHeavyWeapon = phase is Phase.Equip or Phase.Minigun or Phase.Reload or Phase.Rockets;
            if (usingHeavyWeapon) { heldMelee.enabled = false; return; }
            Vector2 heading = phase == Phase.Windup ? aim : FacingHero();
            float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
            if (phase == Phase.Windup)
                angle += district == 2 ? 90 - 180 * Mathf.Clamp01((actionAt-clock)/.85f) :
                    strikes == 2 ? 0 : Mathf.Clamp01((actionAt-clock)/.45f)*360;
            heading = Quaternion.Euler(0,0,angle)*Vector2.right;
            heldMelee.transform.rotation = Quaternion.Euler(0, 0, angle);
            ShowMarker(heldMelee, Body.position + heading * (district == 2 ? 1.65f : 1.3f), Vector2.one * (district == 2 ? 3.2f : 2.4f), Color.white);
        }

        private void ResolveWindup()
        {
            cue.enabled = false;
            Sound(district==0?CityCue.Roll:district==1?CityCue.Ice:CityCue.Blade);
            if (district == 0)
            {
                contacted = false;
                if (Stage == 2) Summon(2);
                Switch(Phase.Roll, .65f);
                return;
            }
            if (district == 2)
            {
                if (Vector2.Dot(aim, ToHero) >= 0 && HeroWithin(Body.position, 3.25f)) HurtHero(20);
                Switch(Phase.Chase, .9f);
                return;
            }
            if (strikes == 2)
            {
                float length = WallDistance(Body.position, aim, 4, .4f);
                if (HitsHero(Body.position, aim, length, .4f, out _)) HurtHero(17);
            }
            else if (HeroWithin(Body.position, 2.5f)) HurtHero(12);
            strikes = (strikes + 1) % 3;
            if (strikes == 0) Switch(Phase.Chase, .8f);
            else PrepareAttack();
        }

        private bool BeginMilestone()
        {
            milestones++;
            sequence = 0;
            if (district == 0) PrepareAttack();
            else if (district == 3) StartVines();
            else if (district == 2) Switch(Phase.Equip, 6f);
            else
            {
                if (milestones == 1) frostAt = clock + 5;
                Warn(Body.position, 2.6f);
                Switch(milestones == 1 ? Phase.IceVolley : Phase.FishVolley, .75f);
            }
            return true;
        }

        private void IceVolley()
        {
            if (clock < actionAt) return;
            cue.enabled = false;
            for (int i = 0; i < 12; i++) Shoot(Vector2.right, i * 30 + sequence * 10, 9, 8);
            if (++sequence == 3) FinishSpecial(.65f);
            else actionAt += .5f;
        }

        private void TickFrost()
        {
            frost ??= CreateMarker("Ледяной круг", Color.cyan, true);
            if (clock >= frostAt + 5) frostAt += 5;
            bool active = clock >= frostAt && clock < frostAt + 2;
            frost.enabled = active;
            HeroMotor.FrostSpeed = active && HeroWithin(Body.position, CityBossTuning.FrostRadius) ? CityBossTuning.Frost : 1;
            if (active)
            {
                frost.sprite=CityCombatInk.Frame(CityMark.Ice,(int)(clock*6));
                PaintCircle(frost, Body.position, CityBossTuning.FrostRadius,new Color(.42f,.84f,1,.65f));
            }
        }

        private void FishVolley()
        {
            if (clock < actionAt) return;
            cue.enabled = false;
            Vector2 target = HeroPosition;
            for (int i = 0; i < 5; i++)
                PlaceGround(target + (Vector2)(Quaternion.Euler(0, 0, i * 72 + sequence * 15) * Vector2.right) * 2.6f,
                    CityBossTuning.FishRadius, .52f, float.PositiveInfinity, true);
            if (++sequence == 3) FinishSpecial(.45f);
            else actionAt += 5;
        }

        private void CallRats(int batch)
        {
            // Damage at landing is evaluated before the first rat of this batch is registered.
            for (int slot = 0; slot < 32 && ratsCalled < 4*(batch+1); slot++)
            {
                var start = arenaCenter + new Vector2((slot % 8 - 3.5f)*3, (slot/8%2==0 ? -1 : 1)*(10-slot/16*2));
                if (!IsFree(start,.35f)) continue;
                var rat = CityBossRat.Create(transform.parent,start,ground[batch*5+ratsCalled%4].Center);
                BindSummonedEnemy(rat);
                rat.Batch=batch;
                rat.Aggressive=alerts[batch];
                rat.gameObject.SetActive(true);
                rats.Add(rat);
                ratsCalled++;
            }
        }

        private void Equip(float dt)
        {
            Vector2 wreck = arenaCenter + new Vector2(4, 1);
            if ((wreck - Body.position).sqrMagnitude > 1 && clock < actionAt)
            {
                Approach(wreck, 3.2f * dt, dt);
                return;
            }
            equipment ??= CreateMarker("Оружие с вертолёта", Color.gray);
            equipment.sprite = CityActorArt.Get("buckle",new Color32(143,151,154,255),
                new[]{"oooooooooooo","ocococococoo","owowowowowoo","oooooooooooo"});
            ShowMarker(equipment, Body.position, new Vector2(1.65f, .48f),
                milestones == 1 ? new Color(.48f,.57f,.60f) : new Color(.79f,.54f,.26f));
            if (milestones == 1) StartMinigunBurst();
            else Switch(Phase.Rockets, .6f);
        }

        private void StartMinigunBurst()
        {
            shotAt = clock;
            SignalWarning();
            Switch(Phase.Minigun, 3);
        }

        private void Minigun()
        {
            if (clock >= actionAt)
            {
                if (++sequence == 3) BeginCrows();
                else Switch(Phase.Reload, 2);
                return;
            }
            if (clock < shotAt) return;
            Shoot(FacingHero(), 0, 5, 13);
            shotAt += .12f;
        }

        private void Rockets()
        {
            if (clock < actionAt) return;
            Sound(CityCue.Launch);
            Vector2 side = Vector2.Perpendicular(FacingHero()) * (sequence % 2 == 0 ? -.38f : .38f);
            RocketCount++;
            muzzleTime=clock;
            PlaceGround(HeroPosition + side, 2, .65f, 2, false);
            sequence++;
            if (sequence == 10) BeginCrows();
            else actionAt += sequence % 2 == 1 ? .3f : 1.5f;
        }

        private void BeginCrows()
        {
            if (equipment != null) equipment.enabled = false;
            Flocks++;
            foreach (var gun in guns) if (gun != null) gun.enabled = false;
            Skin.color = Color.Lerp(baseColor, new Color(.92f,.27f,.20f), .22f * milestones);
            crowOrigin = arenaCenter + Vector2.up * 8;
            aim = (HeroPosition - crowOrigin).normalized;
            if (aim == Vector2.zero) aim = Vector2.down;
            ShowCrowsAtWire();
            contacted = false;
            Warn(HeroPosition, 2);
            // The flock warning wins the reserved voice over the generic giant cue.
            Sound(CityCue.Flock);
            cue.sprite = CityActorArt.Solid;
            cue.transform.rotation = Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,aim));
            ShowMarker(cue,crowOrigin+aim*13.5f,new Vector2(27,5.44f),new Color(.97f,.61f,.22f,.24f));
            Switch(Phase.Crows, 1.65f);
        }

        private void FlyCrows()
        {
            float flight = clock - actionAt;
            if (flight >= 2.8f)
            {
                cue.enabled = false;
                ShowCrowsAtWire();
                FinishSpecial(.35f);
                return;
            }
            if (flight >= 0) cue.enabled = false;
            float distance = flight < 1.8f ? Mathf.Max(0, flight) * 15 : (2.8f - flight) * 27;
            for (int i = 0; i < crows.Length; i++)
            {
                var bird = crows[i];
                bird.flipY=flight>0 && Mathf.Sin(clock*28+i)>.2f;
                Vector2 position = crowOrigin + aim * distance + Vector2.Perpendicular(aim) * ((i - 3) * .68f);
                ShowMarker(bird, position, Vector2.one * .72f, Color.white);
                if (flight < 0 || flight >= 1.8f || contacted || !HeroWithin(position, .68f)) continue;
                contacted = true;
                if (HeroMotor.GetComponent<PlayerDodgeController>()?.IsDodging != true) HurtHero(18);
            }
        }

        private void ShowCrowsAtWire()
        {
            Vector2 wire = Vector2.Perpendicular(aim.sqrMagnitude>.0001f ? aim.normalized : Vector2.down);
            for (int i = 0; i < crows.Length; i++)
            {
                var bird = crows[i] ??= CreateArenaMarker("Ворон", false);
                bird.flipY=false;
                bird.sortingOrder=8;
                bird.sprite = CityActorArt.Crow;
                ShowMarker(bird, crowOrigin + wire * ((i - 3) * .68f), Vector2.one * .66f, Color.white);
            }
        }

        private void PlaceGround(Vector2 target, float radius, float delay, float lifetime, bool poison, bool acid = false)
        {
            Vector2 delta = target - Body.position;
            Vector2 landing = acid ? target : Body.position + delta.normalized * WallDistance(Body.position, delta.normalized, delta.magnitude, .15f);
            var marker = CreateArenaMarker(acid ? "Кислота" : poison ? "Тухлая рыба" : "Ракетный удар", true);
            marker.sprite=CityCombatInk.Frame(CityMark.Incoming,0);
            PaintCircle(marker, landing, radius, new Color(1f,.67f,.2f,.34f));
            var payload = CreateArenaMarker(acid ? "Сгусток" : poison ? "Рыба в полёте" : "Ракета в полёте", false);
            payload.sprite = poison ? CityActorArt.Marlin : acid ? CityActorArt.Sweep(false) :
                CityActorArt.Get("impact",Color.white,new[]{"oo........","owoooooooo","orwwwccrwo","owoooooooo","oo........"});
            payload.sortingOrder=9;
            ground.Add(new GroundEffect { Center = landing, Marker = marker, Delay = clock + delay,
                Origin = district==2 && guns[sequence%2]!=null ?
                    (Vector2)(guns[sequence%2].transform.position+guns[sequence%2].transform.right*.84f) :
                    Body.position, Start = clock, Payload = payload,
                BaseScale = marker.transform.localScale.x, BaseColor = marker.color,
                Lifetime = lifetime, Radius = radius, Poison = poison, Acid = acid, Batch = sequence });
        }

        private SpriteRenderer CreateArenaMarker(string label, bool circular)
        {
            var marker = CreateMarker(label, Color.white, circular);
            marker.transform.SetParent(transform.parent, true);
            return marker;
        }

        private void TickGround()
        {
            for (int i = ground.Count - 1; i >= 0; i--)
            {
                var effect = ground[i];
                if (clock >= effect.Delay + effect.Lifetime)
                {
                    Destroy(effect.Marker.gameObject);
                    ground.RemoveAt(i);
                    continue;
                }
                if (clock < effect.Delay)
                {
                    float progress = Mathf.InverseLerp(effect.Start, effect.Delay, clock);
                    effect.Marker.sprite=CityCombatInk.Frame(CityMark.Incoming,(int)(progress*4));
                    effect.Marker.color=new Color(1,.41f,.12f,.58f+.4f*progress);
                    Vector2 tangent=effect.Center-effect.Origin+Vector2.up*(5-10*progress);
                    effect.Payload.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg);
                    ShowMarker(effect.Payload, Vector2.Lerp(effect.Origin, effect.Center, progress) + Vector2.up * (5*progress*(1-progress)),
                        new Vector2(.48f, .27f), effect.Poison ? BatchTint(effect.Batch,1) : effect.Acid ? Color.green : new Color(1f,.55f,.13f));
                    continue;
                }
                if (effect.Payload != null)
                {
                    Sound(effect.Acid?CityCue.Splash:effect.Poison?CityCue.Bait:CityCue.Blast);
                    Destroy(effect.Payload.gameObject);
                    effect.Payload = null;
                }
                effect.Marker.sprite=CityCombatInk.Frame(effect.Acid?CityMark.Acid:effect.Poison?CityMark.Fish:CityMark.Fire,
                    (int)((clock-effect.Delay)*8));
                float intensity=Mathf.Lerp(.48f,.84f,Mathf.Clamp01((effect.Delay+effect.Lifetime-clock)*4));
                effect.Marker.color = effect.Acid ? new Color(.65f,.96f,.18f,intensity) :
                    effect.Poison ? BatchTint(effect.Batch,intensity) : new Color(1,.63f,.22f,intensity);
                effect.BaseColor = effect.Marker.color;
                effect.BaseScale = effect.Marker.transform.localScale.x;
                if (HeroWithin(effect.Center, effect.Radius))
                {
                    if (effect.Acid) SlowAcid();
                    if (effect.Poison && !alerts[effect.Batch])
                    {
                        alerts[effect.Batch] = true;
                        foreach (var rat in rats) if (rat != null && !rat.IsDead && rat.Batch == effect.Batch) rat.Aggressive = true;
                    }
                    if (clock >= nextGroundHit)
                    {
                        HurtHero(effect.Acid ? CityBossTuning.AcidDamage : effect.Poison ? 3 : 7);
                        nextGroundHit = clock + CityBossTuning.TickPeriod;
                    }
                }
            }
            if (district==1 && ratsCalled/4*5<ground.Count && ground[ratsCalled/4*5].Delay<=clock)
                CallRats(ratsCalled/4);
        }

        internal static Color BatchTint(int batch, float alpha) => batch switch
        {
            0 => new Color(.68f,.9f,.22f,alpha),
            1 => new Color(.21f,.9f,.74f,alpha),
            _ => new Color(.87f,.49f,.95f,alpha)
        };

        private void Shoot(Vector2 direction, float angle, float damage, float speed)
        {
            Vector2 heading = Quaternion.Euler(0, 0, angle) * direction;
            var request = new ProjectileSpawnRequest(Body.position, heading, speed, 2.6f, .15f,
                World | (1 << HeroMotor.gameObject.layer), ActorId, CombatFaction.Enemy, new DamagePacket(ActorId, damage),
                barrelLength:district==2?1.55f:0);
            if(pool.TrySpawn(in request) && district==2)
            {
                muzzleTime=clock;
                Sound(CityCue.Rotary);
            }
        }

        private Vector2 FacingHero() => ToHero.sqrMagnitude > .0001f ? ToHero.normalized : Vector2.down;
        private void Switch(Phase next, float delay = 0) { phase = next; actionAt = clock + delay; }

        private CityFeedback feedback;
        private void Sound(CityCue cue)
        {
            if(Application.isBatchMode)return;
            if(feedback==null)feedback=GetComponentInParent<CityFeedback>();
            feedback?.Play(cue);
        }

        private void Warn(Vector2 position, float radius)
        {
            cue ??= CreateMarker("Подготовка атаки", Color.yellow, true);
            cue.sprite = CityActorArt.Sweep(false);
            PaintCircle(cue, position, radius, new Color(1f,.66f,.18f,.42f));
            SignalWarning();
        }

        private static void PaintCircle(SpriteRenderer marker, Vector2 position, float radius, Color color) =>
            ShowMarker(marker, position, Vector2.one * (radius * 2 / marker.sprite.bounds.size.x), color);

        private void ClearDistrictEffects()
        {
            if (frost != null) { frost.enabled = false; if (HeroMotor != null) HeroMotor.FrostSpeed = 1; }
            if (cue != null) cue.enabled = false;
            if (equipment != null) equipment.enabled = false;
            if (heldMelee != null) heldMelee.enabled = false;
            foreach (var bird in crows)
                if (bird != null) { bird.enabled = false; Destroy(bird.gameObject); }
            foreach (var effect in ground)
            {
                if (effect.Marker != null) { effect.Marker.enabled = false; Destroy(effect.Marker.gameObject); }
                if (effect.Payload != null) { effect.Payload.enabled = false; Destroy(effect.Payload.gameObject); }
            }
            ground.Clear();
            foreach (var rat in rats)
                if (rat != null) { rat.gameObject.SetActive(false); Destroy(rat.gameObject); }
            rats.Clear();
        }
    }
}
