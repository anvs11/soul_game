using Game.Actors;
using Game.Encounters;
using UnityEngine;

namespace Game.AI
{
    public sealed class TeleportNurse : EliteEnemy
    {
        private enum Phase { Patrol, Aim, Shot, Combo, Recover, Slime }
        private static readonly Color Pink = new Color(1f, .28f, .65f);
        private const float BindDuration = 1f;
        private const float ComboRecovery = 1.7f;
        private Phase phase;
        private float timer = .6f, scratch, range, mistTime;
        private Vector2 bolt, heading;
        private SpriteRenderer marker, mist, wrap;
        private float wrapTime;
        private Vector2 releasePosition;
        private string activeBind;
        private Game.UI.CityCombatFigure boundFigure;
        internal override bool SpecialInProgress => phase is Phase.Slime or Phase.Combo || mistTime > 0;
        private Color normal;
        private int attack;
        public override string EnemyTypeId => EnemyTypes.TeleportNurse;
        protected override float Threshold => 60f;
        public bool IsSlime => phase == Phase.Slime;
        internal bool AimingBandage => phase == Phase.Aim;
        internal bool Casting => phase == Phase.Shot;
        internal bool Scratching => phase == Phase.Combo && scratch > .32f;
        internal bool Recovering => phase == Phase.Recover;
        internal Vector2 Aim => heading;
        internal float InjectedAt { get; private set; } = -10;
        internal float TeleportedAt { get; private set; } = -10;
        internal Vector2 TeleportOrigin { get; private set; }
        protected override void Awake()
        {
            base.Awake();
            marker = CreateMarker("Bloodied bandages", Color.white);
            marker.sprite = CityActorArt.Bandages;
            marker.sortingOrder = Skin.sortingOrder + 1;
            wrap = CreateMarker("Unravelling bandages", Color.white);
            wrap.sprite = CityActorArt.Wrap;
            wrap.sortingOrder = Skin.sortingOrder + 3;
            mist = CreateMarker("Pink mist", Pink, circular: true);
            normal = Skin.color;
        }
        protected override void BeginSpecial()
        {
            marker.enabled = false;
            phase = Phase.Slime;
            timer = 2.7f;
            SetTargetable(false);
            Skin.color = new Color(.95f, .4f, .85f, .45f);
        }
        protected override void Tick(float dt)
        {
            if (wrapTime > 0)
            {
                wrapTime -= dt;
                bool bound=HeroStatuses!=null && HeroStatuses.Contains(ActorId,activeBind);
                if (!bound) wrapTime=Mathf.Min(wrapTime,.25f);
                float fall=bound?0f:1f-Mathf.Clamp01(wrapTime/.25f);
                var face=boundFigure!=null?boundFigure.Face:null;
                if(bound) releasePosition=face!=null?(Vector2)face.bounds.center:HeroPosition+Vector2.up*.30f;
                if(face!=null) {
                    wrap.sortingOrder=face.sortingOrder+5;
                    wrap.sortingLayerID=face.sortingLayerID;
                    wrap.flipX=face.flipX;
                }
                wrap.transform.rotation=Quaternion.Euler(0,0,-12*fall);
                float height=face!=null?face.bounds.size.y*.91f:1.55f;
                float scale=height/wrap.sprite.bounds.size.y;
                Vector3 parent=wrap.transform.parent.lossyScale;
                ShowMarker(wrap,releasePosition+Vector2.down*(.44f*fall),
                    new Vector2(scale/Mathf.Max(.001f,Mathf.Abs(parent.x)),scale/Mathf.Max(.001f,Mathf.Abs(parent.y))),
                    new Color(1,1,1,1-fall));
                if (wrapTime <= 0) wrap.enabled = false;
            }
            if (mistTime > 0 && (mistTime -= dt) <= 0) mist.enabled = false;
            timer -= dt;
            switch (phase)
            {
                case Phase.Slime:
                    TickSlime(dt);
                    break;
                case Phase.Aim:
                    if (timer <= 0) { phase = Phase.Shot; bolt = Body.position; range = 5f; }
                    break;
                case Phase.Shot:
                    TickShot(dt);
                    break;
                case Phase.Combo:
                    if (timer <= 0)
                    {
                        phase = Phase.Recover;
                        timer = ComboRecovery;
                        Skin.color = normal;
                        break;
                    }
                    if ((scratch -= dt) <= 0)
                    {
                        scratch += .5f;
                        if (HeroWithin(Body.position, 1.5f)) HurtHero(4);
                    }
                    break;
                case Phase.Recover:
                    if (timer <= 0) phase = Phase.Patrol;
                    break;
                default:
                    if (ToHero.magnitude > 3.8f || CoverBlocksHero) Pursue(2.7f * dt, dt);
                    if (timer > 0 || ToHero.magnitude > 5.5f || !Visible(Body.position, HeroPosition)) break;
                    heading = ToHero.sqrMagnitude > .001f ? ToHero.normalized : Vector2.down;
                    phase = Phase.Aim;
                    SignalWarning();
                    timer = .25f;
                    ShowMarker(marker, Body.position + heading * .7f, Vector2.one * .52f, Color.white);
                    break;
            }
        }
        private void TickSlime(float dt)
        {
            if (HeroWithin(Body.position, 1f))
            {
                SetTargetable(true);
                Apply("mist_stun", ActorStatusKind.Stun, 2f);
                Apply("mist_poison", ActorStatusKind.Poison, 1, true, poison: 2);
                Apply("mist_slow", ActorStatusKind.Slow, 1, true, slow: .65f);
                mistTime = 1f;
                ShowMarker(mist, Body.position, Vector2.one * 2f, new Color(1, .24f, .61f, .36f));
                BeginCombo();
            }
            else if (timer <= 0)
            {
                SetTargetable(true);
                BeginPatrol();
            }
            else Travel(ToHero.normalized, 7f * dt, dt);
        }
        private void TickShot(float dt)
        {
            float requested = Mathf.Min(range, 11f * dt);
            float step = WallDistance(bolt, heading, requested, .13f);
            bool direct = HitsHero(bolt, heading, step, .13f, out float distance);
            bolt += heading * (direct ? distance : step);
            range -= step;
            marker.transform.Rotate(0, 0, 1100f * dt);
            ShowMarker(marker, bolt, Vector2.one * .5f, Color.white);
            if (!direct && range > .001f && step + .001f >= requested) return;
            marker.enabled = false;
            if (direct) {
                var key="bind_"+ ++attack;
                if (HeroStatuses.TryApply(new ActorStatusEffect(ActorId,key,ActorStatusKind.Bind,BindDuration))) {
                    activeBind=key; boundFigure=HeroStatuses.GetComponent<Game.UI.CityCombatFigure>();
                    releasePosition=HeroPosition; wrapTime=BindDuration+.25f;
                }
            }
            TeleportNear(direct ? HeroPosition : bolt, direct);
            if (HeroWithin(Body.position, 1.5f))
            {
                if (direct)
                {
                    HurtHero(5);
                    InjectedAt = Time.time;
                    Apply("syringe_poison_" + attack, ActorStatusKind.Poison, 4f, poison: 2);
                    Apply("syringe_slow_" + attack, ActorStatusKind.Slow, 4f, slow: .75f);
                }
                BeginCombo();
            }
            else BeginPatrol();
        }
        private void TeleportNear(Vector2 point, bool direct)
        {
            // Search one destination and a bounded ring. A world sweep prevents jumping through a door.
            for (int i = direct ? 1 : 0; i <= 8; i++)
            {
                float angle = (i - 1) * Mathf.PI / 4;
                Vector2 candidate = i == 0 ? point : point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.1f;
                Vector2 delta = candidate - Body.position;
                if (delta.sqrMagnitude < .001f || WallDistance(Body.position, delta.normalized, delta.magnitude, .43f) + .001f < delta.magnitude ||
                    !IsFree(candidate, .5f)) continue;
                TeleportedAt = Time.time;
                TeleportOrigin = Body.position;
                Body.position = candidate;
                return;
            }
        }
        private void BeginCombo()
        {
            phase = Phase.Combo;
            timer = 1.5f;
            scratch = 0;
            Skin.color = Pink;
        }
        private void BeginPatrol()
        {
            phase = Phase.Patrol;
            timer = 1.2f;
            Skin.color = normal;
        }
        private void Apply(string id, ActorStatusKind kind, float duration, bool persistent = false, float slow = .5f, float poison = 0)
        {
            HeroStatuses.TryApply(new ActorStatusEffect(ActorId, id, kind, duration, persistent, slow, poison));
        }
        protected override void ClearEffects()
        {
            if (marker != null) marker.enabled = false;
            if (mist != null) mist.enabled = false;
            if (wrap != null) wrap.enabled = false;
            wrapTime = 0;
            if (!Targetable)
            {
                // OnDisable/Death has already removed the entry from the registry.
                SetTargetable(true);
                BeginPatrol();
            }
        }
    }
}
