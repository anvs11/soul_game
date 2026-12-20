using System.Collections.Generic;
using Game.Actors;
using Game.Combat;
using Game.Encounters;
using Game.UI;
using UnityEngine;

namespace Game.AI
{
    internal sealed class CityDistrictEnemy : EliteEnemy
    {
        private enum State { Approach, Warn, Dash, Sweep, SecondSwing, Attack, Recover }
        private readonly List<CityBossRat> rats = new();
        private bool ratReserved;
        private State state;
        private string type;
        private float timer, travelLeft, lockedRange;
        private EnemyPerception senses;
        internal void EnableSearch()
        {
            senses = gameObject.AddComponent<EnemyPerception>();
            senses.Configure(type == EnemyTypes.RatThrower ? 13 : 10,15,3,World);
            senses.EnableCoverNavigation();
        }
        private Vector2 aim, payloadPosition, payloadHeading;
        private int bounces, shots;
        private SpriteRenderer cue, payload, sweep, prop, trail;
        private float trailTime, swingTime;
        internal float TurnSeconds { get; set; } = .35f;
        internal float StapleSeconds { get; set; } = .20f;
        // Clerk staple constants: the burst keeps 3 staples, 5 damage, speed 12,
        // 1.5 s lifetime and 0.2 s spacing; only the hit shape becomes broadside.
        internal const float StapleSpeed = 12f;
        internal const float StapleLifetime = 1.5f;
        internal const float StapleDamage = 5f;
        internal const float StapleRadius = .24f;
        // 0.8 tile broadside across motion; thickness keeps the 10x6 sprite aspect
        // and matches the previous circular hit diameter (0.48).
        internal const float StapleBroadWidth = .8f;
        internal const float StapleThickness = .48f;
        internal static ProjectileSpawnRequest StapleRequest(Vector2 position, Vector2 direction, LayerMask hitMask,
            int ownerActorId) => new ProjectileSpawnRequest(position, direction, StapleSpeed, StapleLifetime,
            StapleRadius, hitMask, ownerActorId, CombatFaction.Enemy, new DamagePacket(ownerActorId, StapleDamage),
            oriented: true, broadWidth: StapleBroadWidth, thickness: StapleThickness);
        internal bool InFlight => state == State.Attack;
        internal Vector2 PayloadPosition => payloadPosition;
        private ProjectilePool shotsPool;
        internal int Bounces => bounces;
        internal int Shots => shots;

        // POLISH-05 diagnostic seam: read-only presentation state for tests and capture metadata.
        internal CityEnemyPersonality Personality => personality;
        internal float VisualClock => visualClock;
        internal bool HeldItemVisible => prop != null && prop.enabled;
        internal float HeldItemSize => prop != null ? prop.transform.localScale.x : 0f;
        internal float HeldItemReach => prop != null
            ? Vector2.Distance(Body.position, prop.transform.position) : 0f;

        private SpriteRenderer figure;
        private int artRole;
        private Vector2 lastPosition;
        private float pace, effort;
        private readonly CityLimb[] limbs=new CityLimb[2];
        private readonly SpriteRenderer[] palms=new SpriteRenderer[2];
        // POLISH-05: presentation-only personality; never read by combat logic.
        private CityEnemyPersonality personality;
        private float visualClock;

        protected override void Awake()
        {
            base.Awake();
            artRole=type switch
            {
                EnemyTypes.CartPusher=>3,EnemyTypes.MarketButcher=>4,EnemyTypes.Cleaner=>5,
                EnemyTypes.Clerk=>6,EnemyTypes.ManholeThrower=>7,_=>8
            };
            personality = CityEnemyPersonality.For(type);
            Skin.forceRenderingOff=true;
            figure=new GameObject("CITY District").AddComponent<SpriteRenderer>();
            figure.transform.SetParent(transform,false);
            figure.sortingOrder=Skin.sortingOrder;
            lastPosition=transform.position;
            prop = CreateMarker("Held item", Color.white);
            prop.sortingOrder = Skin.sortingOrder + 1;
            prop.sprite = type switch
            {
                EnemyTypes.CartPusher => CityActorArt.Cart,
                EnemyTypes.MarketButcher => CityActorArt.Cleaver,
                EnemyTypes.Cleaner => CityActorArt.Mop,
                EnemyTypes.Clerk => CityActorArt.Stapler,
                EnemyTypes.ManholeThrower => CityActorArt.Cover,
                _ => CityActorArt.Rat
            };
        }

        private void LateUpdate()
        {
            figure.enabled=Skin.enabled && !IsDead;
            if(!figure.enabled)
            {
                prop.enabled=false;
                for(int i=0;i<2;i++)
                {
                    limbs[i]?.Hide();
                    if(palms[i]!=null)palms[i].enabled=false;
                }
                return;
            }
            if(Time.timeScale==0)return;
            float distance=Vector2.Distance(transform.position,lastPosition);
            lastPosition=transform.position;
            pace+=distance*(artRole switch {3=>7,4=>4,5=>5,6=>8,7=>4.5f,_=>9});
            int step=distance>.001f?Mathf.RoundToInt(Mathf.Sin(pace)):0;
            Vector2 look=state is State.Approach or State.Recover?Look:aim;
            int face=look.y>.68f?2:look.y<-.68f?0:1;
            figure.flipX=look.x<0;
            int reach=state==State.Warn?-1:state is State.Attack or State.Dash || swingTime>0?1:0;
            visualClock+=Time.deltaTime;
            bool acting=state is State.Attack or State.Dash;
            float bob=personality.Bob(visualClock);
            effort=Mathf.MoveTowards(effort,acting?1:0,Time.deltaTime*(acting?11:5));
            float lean=personality.LeanRoll(look.x,acting);
            if(artRole==3)lean=Mathf.Lerp(personality.LeanRoll(look.x,false),personality.LeanRoll(look.x,true),effort);
            if(artRole==6)lean*=.34f;
            figure.sprite=Game.UI.CityFigure.Draw((artRole-1)/2,face,step,reach,artRole,true);
            figure.transform.localPosition=Vector3.up*(reach<0?.16f:.27f)+Vector3.up*bob;
            figure.transform.localRotation=Quaternion.Euler(0,0,lean-look.x*reach*12);
            figure.transform.localScale=Vector3.one*personality.FigureScale;
            figure.color=Skin.color;
            PoseHands(look,reach,step);
        }

        private void PoseHands(Vector2 look,int reach,int step)
        {
            bool two=artRole is 3 or 5 or 7;
            bool back=look.y>.68f;
            prop.sortingOrder=figure.sortingOrder+(back?-2:2);
            prop.flipY=look.x<0;
            float size=artRole switch {3=>.24f,4=>.39f,5=>.19f,6=>.21f,7=>.34f,_=>.228f};
            int coat=artRole switch {3=>0xbc4432,4=>0xb49b88,5=>0x295a6f,6=>0x6991a2,7=>0xc38534,_=>0x794363};
            int skin=artRole==5?0xe8a537:artRole==7?0x685143:0x8db07b;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var limb=limbs[i]??=new CityLimb(figure,coat,skin);
                var palm=palms[i]??=CityLimb.Part(figure,"District fingers",skin);
                Vector2 shoulder=transform.InverseTransformPoint(figure.transform.TransformPoint(
                    new Vector3(side*(artRole is 4 or 7?.32f:artRole==5?.13f:.21f),-.04f)));
                bool hold=prop.enabled && (i==0 || two);
                Vector2 wrist;
                if(hold)
                {
                    Vector2 grip=artRole switch
                    {
                        3=>new Vector2(-.40f+.065f*side,.305f),
                        4=>new Vector2(-.31f,-.04f),
                        5=>new Vector2(-.12f+side*.17f,.035f),
                        6=>new Vector2(-.23f,-.13f),
                        7=>new Vector2(.27f*side,-.17f),
                        _=>new Vector2(.04f,-.02f)
                    };
                    if(prop.flipY)grip.y=-grip.y;
                    wrist=transform.InverseTransformPoint(prop.transform.TransformPoint(grip));
                }
                else
                {
                    float twitch=artRole==8?.09f*Mathf.Sin(visualClock*16):0;
                    wrist=shoulder+new Vector2(side*.088f+step*.055f,-.34f+twitch)
                        +look*(reach==1?.44f:.08f);
                }
                limb.Pose(shoulder,wrist,new Vector2(side*.21f,-.35f),size,prop.sortingOrder-1);
                palm.enabled=true;
                palm.sortingOrder=prop.sortingOrder+1;
                palm.sprite=CityLimb.Piece(2,skin);
                palm.flipY=prop.flipY;
                palm.transform.localPosition=wrist;
                palm.transform.localRotation=hold?prop.transform.localRotation:Quaternion.identity;
                palm.transform.localScale=Vector3.one*size*(artRole==3?.76f:1);
            }
        }

        private void AnimateItem(float dt)
        {
            if (trailTime > 0)
            {
                trailTime -= dt;
                trail.enabled = trailTime > 0;
                trail.color = new Color(1, .83f, .29f, Mathf.Clamp01(trailTime / .16f));
            }
            if (state == State.Attack && type != EnemyTypes.Clerk) { prop.enabled = false; return; }
            Vector2 direction = state == State.Approach || state == State.Recover ? ToHero.normalized : aim;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            bool melee = type is EnemyTypes.Cleaner or EnemyTypes.MarketButcher;
            if (swingTime > 0)
            {
                swingTime -= dt;
                angle += personality.ItemSwingDegrees * (1 - swingTime / .16f) - 90;
            }
            else if (melee && state == State.Sweep) angle -= 90;
            float size = (melee ? 1.12f : type == EnemyTypes.CartPusher ? .86f : .52f) * personality.ItemSize;
            float reach = (state == State.Warn ? .35f : swingTime > 0 ? 1f : .55f) * personality.ItemReach;
            if (type == EnemyTypes.Clerk && state == State.Attack && timer > .12f) reach = .36f * personality.ItemReach;
            prop.transform.rotation = Quaternion.Euler(0, 0, angle);
            ShowMarker(prop, Body.position + (Vector2)(prop.transform.right * reach), Vector2.one * size, Color.white);
        }

        public override string EnemyTypeId => type;

        internal static CityDistrictEnemy Create(string type, Transform parent, Projectile projectile)
        {
            var actor = new GameObject(type);
            actor.SetActive(false);
            actor.transform.SetParent(parent, false);
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            actor.AddComponent<CircleCollider2D>().radius = .46f;
            var skin = actor.AddComponent<SpriteRenderer>();
            skin.sortingOrder = 3;
            Color clothing = type switch
            {
                EnemyTypes.CartPusher => new Color(.75f,.49f,.31f),
                EnemyTypes.MarketButcher => new Color(.93f,.89f,.78f),
                EnemyTypes.Cleaner => new Color(.30f,.58f,.78f),
                EnemyTypes.Clerk => new Color(.61f,.48f,.80f),
                EnemyTypes.ManholeThrower => new Color(.49f,.65f,.56f),
                _ => new Color(.64f,.55f,.39f)
            };
            skin.sprite = CityActorArt.Figure(type, clothing);
            actor.AddComponent<ActorIdentity>().SetFaction(CombatFaction.Enemy);
            actor.AddComponent<DamageReceiver>().Configure(type is EnemyTypes.Cleaner or EnemyTypes.MarketButcher ? 30 : 25.5f, 0, .09f);
            var enemy = actor.AddComponent<CityDistrictEnemy>();
            enemy.type = type;
            if (type == EnemyTypes.Clerk)
            {
                enemy.shotsPool = actor.AddComponent<ProjectilePool>();
                enemy.shotsPool.Configure(projectile, 9, CityActorArt.Staple);
            }
            return enemy;
        }

        protected override void Tick(float dt)
        {
            timer -= dt;
            if (senses != null)
            {
                bool detected = senses.Tick(HeroMotor.transform,HeroMotor.GetComponent<DamageReceiver>(),dt);
                if (state == State.Approach && (!detected || !senses.HasLineOfSight))
                {
                    if (detected && Vector2.Distance(senses.PursuitPosition,Body.position) > .3f)
                        Approach(senses.PursuitPosition,2.15f*dt,dt);
                    return;
                }
            }
            AnimateItem(dt);
            switch (state)
            {
                case State.Approach: BeginWhenReady(dt); break;
                case State.Warn: if (timer <= 0) StartAttack(); break;
                case State.Dash: Dash(dt); break;
                case State.Sweep:
                    if (timer > 0) break;
                    Swing(type == EnemyTypes.Cleaner, aim);
                    if (type != EnemyTypes.Cleaner) { Recover(); break; }
                    state = State.SecondSwing;
                    timer = TurnSeconds;
                    break;
                case State.SecondSwing:
                    if ((senses == null || senses.HasLineOfSight) && timer > .05f && ToHero.sqrMagnitude > .0001f)
                    {
                        float step = 180 * dt / .25f;
                        float turn = Mathf.Clamp(Vector2.SignedAngle(aim, ToHero), -step, step);
                        aim = Quaternion.Euler(0, 0, turn) * aim;
                    }
                    ShowSweep(true);
                    if (timer <= 0) { Swing(true, aim); Recover(); }
                    break;
                case State.Attack:
                    if (type == EnemyTypes.Clerk) ShootStaple();
                    else MovePayload(dt);
                    break;
                case State.Recover: if (timer <= 0) state = State.Approach; break;
            }
        }

        private void BeginWhenReady(float dt)
        {
            float range = type is EnemyTypes.MarketButcher or EnemyTypes.Cleaner ? 4.7f :
                type == EnemyTypes.RatThrower ? 12f : 7f;
            if (ToHero.sqrMagnitude > range * range || CoverBlocksHero)
            {
                Pursue(2.15f * dt, dt);
                return;
            }
            if (type == EnemyTypes.RatThrower)
            {
                if (rats.Count >= 2 || (RoomBudget != null && !RoomBudget.ReserveRat())) return;
                ratReserved = true;
            }
            lockedRange = ToHero.magnitude;
            aim = ToHero.sqrMagnitude > .0001f ? ToHero.normalized : Vector2.down;
            cue ??= CreateMarker("Подготовка атаки", Color.yellow);
            cue.sprite = CityActorArt.Solid;
            float length = WallDistance(Body.position, aim, Mathf.Min(range, ToHero.magnitude), .18f);
            cue.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            ShowMarker(cue, Body.position + aim * length * .5f,
                new Vector2(length / cue.sprite.bounds.size.x, .13f / cue.sprite.bounds.size.y), new Color(1f,.66f,.17f,.8f));
            SignalWarning();
            timer = .45f;
            state = State.Warn;
        }

        private void StartAttack()
        {
            cue.enabled = false;
            switch (type)
            {
                case EnemyTypes.MarketButcher:
                case EnemyTypes.Cleaner:
                    travelLeft = Mathf.Clamp(lockedRange - .55f, .35f, 4.5f);
                    state = State.Dash;
                    break;
                case EnemyTypes.Clerk:
                    shots = 0;
                    timer = 0;
                    state = State.Attack;
                    break;
                default:
                    payload ??= CreateMarker("Летящий предмет", Color.white);
                    payload.sprite = prop.sprite;
                    payload.sortingOrder = Skin.sortingOrder + 1;
                    payloadPosition = Body.position;
                    payloadHeading = aim;
                    travelLeft = type == EnemyTypes.RatThrower ? Mathf.Min(lockedRange, 11) : 22;
                    bounces = 0;
                    state = State.Attack;
                    break;
            }
        }

        private void Dash(float dt)
        {
            if (travelLeft > .02f)
            {
                float moved = Travel(aim, Mathf.Min(travelLeft, 8.5f * dt), dt);
                travelLeft -= moved;
                if (moved > .001f) return;
            }
            state = State.Sweep;
            timer = .28f;
            ShowSweep(type == EnemyTypes.Cleaner);
            SignalWarning();
        }

        private void ShowSweep(bool half)
        {
            sweep ??= CreateMarker("Strike area", Color.white);
            sweep.sprite = CityActorArt.Sweep(half);
            sweep.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            ShowMarker(sweep, Body.position, Vector2.one * 4, Color.white);
        }

        private void Swing(bool sector, Vector2 heading)
        {
            swingTime = .16f;
            sweep.enabled = false;
            if ((!sector || Vector2.Dot(ToHero, heading) >= 0) && HeroWithin(Body.position, 2))
                HurtHero(sector ? 8 : 13);
        }

        private void ShootStaple()
        {
            if (timer > .00001f) return;
            var request = StapleRequest(Body.position, aim, World | (1 << HeroMotor.gameObject.layer), ActorId);
            shotsPool.TrySpawn(in request);
            if (++shots == 3) Recover();
            else timer += StapleSeconds;
        }

        private void MovePayload(float dt)
        {
            bool cart = type == EnemyTypes.CartPusher;
            bool rat = type == EnemyTypes.RatThrower;
            float radius = cart ? .46f : .24f;
            float distance = Mathf.Min(travelLeft, (cart ? 10 : rat ? 12 : 11) * dt);
            var wall = Physics2D.CircleCast(payloadPosition, radius, payloadHeading, distance, World);
            if (!rat && HitsHero(payloadPosition, payloadHeading, distance, radius, out float hitDistance)
                && (wall.collider == null || hitDistance < wall.distance))
            {
                StrikeWithPayload(cart);
                Recover();
                return;
            }
            float moved = wall.collider == null ? distance : Mathf.Max(0, wall.distance - .025f);
            payloadPosition += payloadHeading * moved;
            travelLeft -= moved;
            if (cart || rat)
                payload.flipX = payloadHeading.x < 0;
            else payload.transform.Rotate(0, 0, dt * 540);
            ShowMarker(payload, payloadPosition, Vector2.one * (cart ? 1.05f : .55f), Color.white);
            if (wall.collider != null)
            {
                if (cart)
                {
                    if (HeroWithin(payloadPosition, 2)) HurtHero(13);
                    Recover();
                }
                else if (rat) LandRat();
                else if (bounces >= 3) Recover();
                else
                {
                    bounces++;
                    if (bounces == 3) travelLeft = 6;
                    payloadHeading = Vector2.Reflect(payloadHeading, wall.normal).normalized;
                    trail ??= CreateMarker("Ricochet", Color.yellow);
                    trail.sortingOrder = Skin.sortingOrder + 1;
                    trail.sprite = CityActorArt.Solid;
                    trailTime = .16f;
                    trail.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(payloadHeading.y, payloadHeading.x) * Mathf.Rad2Deg);
                    float length = WallDistance(payloadPosition, payloadHeading, 1.3f);
                    ShowMarker(trail, payloadPosition + payloadHeading * length * .5f, new Vector2(length,.09f), Color.yellow);
                }
            }
            else if (travelLeft <= .01f)
            {
                if (rat) LandRat();
                else Recover();
            }
        }

        private void StrikeWithPayload(bool cart)
        {
            if (!HurtHero(cart || bounces == 0 ? 11 : 8)) return;
            if (cart || bounces > 0) HeroMotor.BeginKnockback(payloadHeading, 1);
            if (!cart)
                HeroStatuses?.TryApply(new ActorStatusEffect(ActorId, "manhole/" + Time.fixedTimeAsDouble,
                    ActorStatusKind.Stun, bounces == 0 ? .5f : .3f));
        }

        private void LandRat()
        {
            if (ratReserved)
            {
                var rat = CityBossRat.Create(transform.parent, payloadPosition, HeroPosition);
                BindSummonedEnemy(rat);
                rat.Aggressive = true;
                rat.CanPoison = true;
                ratReserved = false;
                rats.Add(rat);
                rat.Died += () =>
                {
                    if (rats.Remove(rat)) RoomBudget?.ReleaseRat();
                };
                rat.gameObject.SetActive(true);
            }
            Recover();
        }

        private void Recover()
        {
            if (payload != null) payload.enabled = false;
            timer = type switch
            {
                EnemyTypes.CartPusher => 1.2f,
                EnemyTypes.Clerk => 1.8f,
                EnemyTypes.ManholeThrower => 1.65f,
                EnemyTypes.RatThrower => 3f,
                _ => 1.5f
            };
            state = State.Recover;
        }

        protected override void ClearEffects()
        {
            state = State.Approach;
            visualClock = 0f;
            if (cue != null) cue.enabled = false;
            if (trail != null) trail.enabled = false;
            if (prop != null) prop.enabled = false;
            if (sweep != null) sweep.enabled = false;
            if (payload != null) payload.enabled = false;
            if (shotsPool != null) shotsPool.ClearActive();
            if (ratReserved) RoomBudget?.ReleaseRat();
            ratReserved = false;
            foreach (var rat in rats)
            {
                RoomBudget?.ReleaseRat();
                if (rat != null) { rat.gameObject.SetActive(false); Destroy(rat.gameObject); }
            }
            rats.Clear();
        }
    }
}
