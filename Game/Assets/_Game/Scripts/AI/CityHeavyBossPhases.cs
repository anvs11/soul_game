using System.Collections.Generic;
using Game.Actors;
using Game.Combat;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private enum Phase { Chase, Windup, Roll, StreetBurst, IceVolley, FishVolley, Equip, Minigun, Reload, Rockets, Crows }

        private sealed class GroundEffect
        {
            public Vector2 Center;
            public SpriteRenderer Marker;
            public SpriteRenderer Payload;
            public Vector2 Origin;
            public float Start, Delay, Lifetime, Radius;
            public bool Poison;
        }

        private readonly List<GroundEffect> ground = new();
        private readonly List<CityBossRat> rats = new();
        private readonly SpriteRenderer[] crows = new SpriteRenderer[7];
        private Phase phase;
        private Vector2 arenaCenter, aim, crowOrigin;
        private float clock, actionAt, shotAt, frostAt, nextGroundHit;
        private int milestones, sequence, strikes;
        private bool contacted, ratsAggressive;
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
            ShowHeldMelee();
            TickGround();
            if (district == 1 && milestones > 0) TickFrost();
            if (phase == Phase.Chase)
            {
                if (BeginMilestone()) return;
                float radius = district == 0 ? 8 : district == 1 ? 2.4f : 3.25f;
                if (ToHero.sqrMagnitude > radius * radius || CoverBlocksHero)
                {
                    float speed = district == 2 ? 2.25f * (1 + milestones * .10f) :
                        district == 1 ? 2.65f * (milestones == 2 ? 1.15f : 1f) : 2.2f;
                    Pursue(speed * dt, dt);
                    return;
                }
                if (clock < actionAt) return;
                aim = FacingHero();
                Warn(Body.position, district == 0 ? 1 : radius);
                Switch(Phase.Windup, district == 2 ? .85f : .45f);
                return;
            }
            switch (phase)
            {
                case Phase.Windup:
                    if (clock >= actionAt) ResolveWindup();
                    break;
                case Phase.Roll:
                    if (!contacted && HeroWithin(Body.position, 1.15f)) { contacted = true; HurtHero(16); }
                    if (clock >= actionAt || Travel(aim, 9.5f * dt, dt) <= .005f)
                    {
                        sequence = 0;
                        Switch(Phase.StreetBurst);
                    }
                    break;
                case Phase.StreetBurst:
                    if (clock < actionAt) break;
                    Shoot(FacingHero(), -8, 8, 11);
                    Shoot(FacingHero(), 8, 8, 11);
                    if (++sequence == 3) Switch(Phase.Chase, .8f);
                    else actionAt += .24f;
                    break;
                case Phase.IceVolley: IceVolley(); break;
                case Phase.FishVolley: FishVolley(); break;
                case Phase.Equip: Equip(dt); break;
                case Phase.Minigun: Minigun(); break;
                case Phase.Reload:
                    if (clock >= actionAt) StartMinigunBurst();
                    break;
                case Phase.Rockets: Rockets(); break;
                case Phase.Crows: FlyCrows(); break;
            }
        }

        private void ShowHeldMelee()
        {
            if (district == 0) return;
            heldMelee ??= CreateMarker(district == 1 ? "Замороженный марлин" : "Лопасть вертолёта", Color.white);
            heldMelee.sprite = district == 1 ? CityActorArt.Marlin : CityActorArt.Blade;
            heldMelee.sortingOrder = Skin.sortingOrder + 1;
            bool usingHeavyWeapon = phase is Phase.Equip or Phase.Minigun or Phase.Reload or Phase.Rockets;
            if (usingHeavyWeapon) { heldMelee.enabled = false; return; }
            Vector2 heading = FacingHero();
            float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
            if (phase == Phase.Windup)
                angle += (district == 1 && strikes == 2 ? 0 : Mathf.Clamp01((actionAt - clock) / .45f) * 360);
            heldMelee.transform.rotation = Quaternion.Euler(0, 0, angle);
            ShowMarker(heldMelee, Body.position + heading * .62f, Vector2.one * (district == 2 ? 2 : 1.65f), Color.white);
        }

        private void ResolveWindup()
        {
            cue.enabled = false;
            if (district == 0)
            {
                contacted = false;
                Switch(Phase.Roll, .62f);
                return;
            }
            if (district == 2)
            {
                if (HeroWithin(Body.position, 3.25f)) HurtHero(20);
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
            Switch(Phase.Chase, strikes == 0 ? .8f : .25f);
        }

        private bool BeginMilestone()
        {
            if (district == 0 || milestones == 2 ||
                bossHealth.Health > bossHealth.MaxHealth * (2 - milestones) / 3f) return false;
            milestones++;
            sequence = 0;
            if (district == 2) Switch(Phase.Equip, 3.5f);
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
            if (++sequence == 3) Switch(Phase.Chase, .65f);
            else actionAt += .5f;
        }

        private void TickFrost()
        {
            frost ??= CreateMarker("Ледяной круг", Color.cyan, true);
            bool active = clock >= frostAt && clock < frostAt + 2;
            if (clock >= frostAt + 5) frostAt += 5;
            frost.enabled = active;
            if (!active) return;
            PaintCircle(frost, Body.position, 5.5f, new Color(.30f,.75f,1f,.30f));
            if (HeroWithin(Body.position, 5.5f))
                HeroStatuses?.TryApply(new ActorStatusEffect(ActorId, "frost/" + Mathf.FloorToInt(clock * 10),
                    ActorStatusKind.Slow, .16f, slowMultiplier: .72f));
        }

        private void FishVolley()
        {
            if (clock < actionAt) return;
            cue.enabled = false;
            Vector2 target = HeroPosition;
            for (int i = 0; i < 5; i++)
                PlaceGround(target + (Vector2)(Quaternion.Euler(0, 0, i * 72 + sequence * 15) * Vector2.right) * 2.6f,
                    1.5f, .52f, float.PositiveInfinity, true);
            int spawned = 0;
            for (int slot = 0; slot < 12 && spawned < 4; slot++)
            {
                var start = arenaCenter + new Vector2((slot % 6 - 2.5f) * 3.2f, slot < 6 ? -8 : 8);
                if (!IsFree(start, .35f)) continue;
                var rat = CityBossRat.Create(transform.parent, start, ground[ground.Count - 5 + spawned].Center);
                BindSummonedEnemy(rat);
                rat.Aggressive = ratsAggressive;
                rat.gameObject.SetActive(true);
                rats.Add(rat);
                spawned++;
            }
            if (++sequence == 3) Switch(Phase.Chase, .45f);
            else actionAt += 5;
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
            Vector2 side = Vector2.Perpendicular(FacingHero()) * (sequence % 2 == 0 ? -.38f : .38f);
            PlaceGround(HeroPosition + side, 2, .65f, 2, false);
            sequence++;
            if (sequence == 10) BeginCrows();
            else actionAt += sequence % 2 == 1 ? .3f : 1.5f;
        }

        private void BeginCrows()
        {
            equipment.enabled = false;
            Skin.color = Color.Lerp(baseColor, new Color(.92f,.27f,.20f), .22f * milestones);
            crowOrigin = arenaCenter + Vector2.up * 8;
            aim = (HeroPosition - crowOrigin).normalized;
            if (aim == Vector2.zero) aim = Vector2.down;
            contacted = false;
            Warn(HeroPosition, 2);
            Switch(Phase.Crows, .85f);
        }

        private void FlyCrows()
        {
            float flight = clock - actionAt;
            if (flight >= 2.8f)
            {
                cue.enabled = false;
                ShowCrowsAtWire();
                Switch(Phase.Chase, .35f);
                return;
            }
            if (flight >= 0) cue.enabled = false;
            float distance = flight < 1.8f ? Mathf.Max(0, flight) * 15 : (2.8f - flight) * 27;
            for (int i = 0; i < crows.Length; i++)
            {
                var bird = crows[i];
                Vector2 position = crowOrigin + aim * distance + Vector2.Perpendicular(aim) * ((i - 3) * .68f);
                ShowMarker(bird, position, Vector2.one * .72f, Color.white);
                if (flight < 0 || flight >= 1.8f || contacted || !HeroWithin(position, .68f)) continue;
                contacted = true;
                if (HeroMotor.GetComponent<PlayerDodgeController>()?.IsDodging != true) HurtHero(18);
            }
        }

        private void ShowCrowsAtWire()
        {
            for (int i = 0; i < crows.Length; i++)
            {
                var bird = crows[i] ??= CreateArenaMarker("Ворон", false);
                bird.sprite = CityActorArt.Crow;
                ShowMarker(bird, crowOrigin + Vector2.right * ((i - 3) * .68f), Vector2.one * .66f, Color.white);
            }
        }

        private void PlaceGround(Vector2 target, float radius, float delay, float lifetime, bool poison)
        {
            Vector2 delta = target - Body.position;
            Vector2 landing = Body.position + delta.normalized * WallDistance(Body.position, delta.normalized, delta.magnitude, .15f);
            var marker = CreateArenaMarker(poison ? "Тухлая рыба" : "Ракетный удар", true);
            PaintCircle(marker, landing, radius, new Color(1f,.67f,.2f,.34f));
            var payload = CreateArenaMarker(poison ? "Рыба в полёте" : "Ракета в полёте", false);
            ground.Add(new GroundEffect { Center = landing, Marker = marker, Delay = clock + delay,
                Origin = Body.position, Start = clock, Payload = payload,
                Lifetime = lifetime, Radius = radius, Poison = poison });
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
                    ShowMarker(effect.Payload, Vector2.Lerp(effect.Origin, effect.Center, progress),
                        new Vector2(.48f, .27f), effect.Poison ? new Color(.83f,.92f,.33f) : new Color(1f,.55f,.13f));
                    continue;
                }
                if (effect.Payload != null)
                {
                    Destroy(effect.Payload.gameObject);
                    effect.Payload = null;
                }
                effect.Marker.color = effect.Poison ? new Color(.50f,.81f,.23f,.40f) : new Color(.96f,.32f,.11f,.48f);
                if (HeroWithin(effect.Center, effect.Radius))
                {
                    if (effect.Poison && !ratsAggressive)
                    {
                        ratsAggressive = true;
                        foreach (var rat in rats) if (rat != null) rat.Aggressive = true;
                    }
                    if (clock >= nextGroundHit)
                    {
                        HurtHero(effect.Poison ? 3 : 7);
                        nextGroundHit = clock + .5f;
                    }
                }
            }
        }

        private void Shoot(Vector2 direction, float angle, float damage, float speed)
        {
            Vector2 heading = Quaternion.Euler(0, 0, angle) * direction;
            var request = new ProjectileSpawnRequest(Body.position, heading, speed, 2.6f, .15f,
                World | (1 << HeroMotor.gameObject.layer), ActorId, CombatFaction.Enemy, new DamagePacket(ActorId, damage));
            pool.TrySpawn(in request);
        }

        private Vector2 FacingHero() => ToHero.sqrMagnitude > .0001f ? ToHero.normalized : Vector2.down;
        private void Switch(Phase next, float delay = 0) { phase = next; actionAt = clock + delay; }

        private void Warn(Vector2 position, float radius)
        {
            cue ??= CreateMarker("Подготовка атаки", Color.yellow, true);
            PaintCircle(cue, position, radius, new Color(1f,.66f,.18f,.42f));
            SignalWarning();
        }

        private static void PaintCircle(SpriteRenderer marker, Vector2 position, float radius, Color color) =>
            ShowMarker(marker, position, Vector2.one * (radius * 2 / marker.sprite.bounds.size.x), color);

        private void ClearDistrictEffects()
        {
            if (frost != null) frost.enabled = false;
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
