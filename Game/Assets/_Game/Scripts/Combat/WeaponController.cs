using System;
using Game.Actors;
using Game.Input;
using UnityEngine;
namespace Game.Combat
{
    [RequireComponent(typeof(ActorMotor2D), typeof(ActorIdentity), typeof(DamageReceiver))]
    [RequireComponent(typeof(MeleeAttack), typeof(AutoAimSelector))]
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponDefinition definition;
        private WeaponDefinition equippedDefinition;
        [SerializeField] private MonoBehaviour projectileSpawner;
        [SerializeField] private LayerMask hitMask = ~0;
        private WeaponRuntimeState state;
        private ActorMotor2D motor;
        private ActorIdentity identity;
        private DamageReceiver health;
        private MeleeAttack melee;
        private AutoAimSelector selector;
        public Vector2 AimDirection => aim;
        private bool controlsEnabled = true;
        private Vector2 aim = Vector2.down;
        private long attackId;
        private int citySeed, cityShots, bladeSwings;
        private bool cityCritical;
        internal CityFirearm Family { get; private set; }
        internal CityBlade Blade { get; private set; }
        internal CityModule Module { get; set; }
        internal float DrawStrength { get; private set; }
        internal float Windup { get; private set; }
        internal int Combo { get; private set; }
        private float comboUntil;
        private Vector2 hammerAim;
        internal float Noise => Family switch {CityFirearm.Bow=>1,CityFirearm.Shotgun=>13,CityFirearm.Rifle=>11,_=>9};
        internal string Icon => State.IsMelee ? Blade switch
        {
            CityBlade.Katana=>"Katana", CityBlade.Hammer=>"Hammer", _=>"Knife"
        } : Family switch
        {
            CityFirearm.SubmachineGun=>"SubmachineGun", CityFirearm.Carbine=>"Carbine",
            CityFirearm.Rifle=>"Rifle", CityFirearm.Shotgun=>"Shotgun", CityFirearm.Bow=>"Bow", _=>"Gun"
        };
        internal void SetBlade(CityBlade value)
        {
            Blade=value;
            CancelGestures();
            Changed?.Invoke();
        }
        private void CancelGestures()
        {
            Combo=0;
            DrawStrength=Windup=0;
        }
        private bool sewerTorchAvailable;
        private float torchCooldown;
        internal bool TorchReadyMode => sewerTorchAvailable && State.Selected && State.Magazine == 0 && State.ReserveAmmo == 0;
        internal void EnableSewerTorch() => sewerTorchAvailable = true;
        public event Action Changed;
        internal event Action Struck;
        internal static event Action<WeaponController,Vector2> Fired;
        public WeaponRuntimeState State => state ?? (state = new WeaponRuntimeState(definition));
        internal void EquipCityStarter() => EquipCityFirearm(CityFirearm.Pistol, true);
        internal void EquipCityFirearm(CityFirearm family, bool cityPistol, int? magazine = null, int? reserve = null)
        {
            string resource = family switch
            {
                CityFirearm.SubmachineGun => "CitySubmachineGun",
                CityFirearm.Carbine => "CityCarbine",
                _ => cityPistol ? "Stage5CityPistol" : null
            };
            var weapon = family is CityFirearm.Rifle or CityFirearm.Shotgun or CityFirearm.Bow ?
                WeaponDefinition.Extra(family) : resource == null ? definition : Resources.Load<WeaponDefinition>(resource);
            if (weapon == null) throw new InvalidOperationException("Missing firearm resource: " + resource);
            var next = new WeaponRuntimeState(weapon);
            next.KnifeRecoveryMultiplier = State.KnifeRecoveryMultiplier;
            next.RestoreForEncounter(magazine ?? next.Magazine, reserve ?? next.ReserveAmmo, State.Stamina, State.IsMelee);
            equippedDefinition = weapon;
            state = next;
            Family=family;
            CancelGestures();
            Changed?.Invoke();
        }
        internal void EnableCityCriticals(int seed)
        {
            cityCritical = true;
            citySeed = seed;
        }
        internal bool CityBossPractice { get; set; }
        public void Configure(WeaponDefinition settings, MonoBehaviour spawner)
        {
            if (isActiveAndEnabled || state != null) throw new InvalidOperationException("Configure a disabled, unused controller.");
            if (!(spawner is IProjectileSpawner)) throw new ArgumentException("Expected IProjectileSpawner.", nameof(spawner));
            definition = settings; projectileSpawner = spawner;
        }
        private void OnEnable()
        {
            motor = GetComponent<ActorMotor2D>(); identity = GetComponent<ActorIdentity>(); health = GetComponent<DamageReceiver>();
            melee = GetComponent<MeleeAttack>(); selector = GetComponent<AutoAimSelector>();
            if (definition == null || !(projectileSpawner is IProjectileSpawner))
            { Debug.LogError("WeaponController requires definition and IProjectileSpawner.", this); enabled = false; return; }
            _ = State;
            motor.CommandSampled += OnCommand;
        }
        private void OnDisable() { if (motor != null) motor.CommandSampled -= OnCommand; state?.CancelReload(); CancelGestures(); }
        public void SetControlsEnabled(bool value)
        {
            controlsEnabled = value;
            if(!value) CancelGestures();
            if (!value && state != null && state.IsReloading) { state.CancelReload(); }
        }
        private void OnCommand(PlayerCommand command)
        {
            if (!controlsEnabled || health.IsDead || Time.deltaTime <= 0) return;
            float beforeStamina = State.Stamina;
            int beforeMagazine = State.Magazine, beforeReserve = State.ReserveAmmo;
            bool beforeReload = State.IsReloading, beforeSelected = State.Selected;

            var permissions = motor.Permissions;
            if (command.SwitchPressed && permissions.CanSwitchWeapon)
            {
                CancelGestures();
                State.SetSelected(!State.Selected);
            }
            if(!permissions.CanAttack) CancelGestures();
            State.Advance(Time.deltaTime, command.AttackHeld);
            torchCooldown = Mathf.Max(0, torchCooldown - Time.deltaTime);
            var firearm = equippedDefinition ?? definition;
            var target = selector.Select(transform.position, State.IsMelee ? MeleeWeaponDefinition.For(Blade,Combo==2).Range : TorchReadyMode ? MeleeAttack.Radius : firearm.TargetRange, identity.ActorId);
            if (target != null)
            {
                Vector2 offset = target.transform.position - transform.position;
                if (offset.sqrMagnitude > .0001f) { aim = offset.normalized; }
            }
            else if (command.Move.sqrMagnitude > .0001f) aim = command.Move.normalized;
            if (permissions.CanAttack && command.AttackHeld && TorchReadyMode)
            {
                if (torchCooldown <= 0)
                {
                    torchCooldown = .88f;
                    melee.Swing(transform.position, aim, identity.ActorId, identity.Faction, hitMask, ++attackId, 8);
                }
            }
            else if (permissions.CanAttack && State.Selected)
            {
                if(Family!=CityFirearm.Bow)
                {
                    if(command.AttackHeld) Shoot(firearm,0);
                }
                else if(command.AttackHeld && State.Magazine>0 && !State.IsReloading)
                    DrawStrength=Mathf.Min(1,DrawStrength+Time.deltaTime/.85f);
                else if(DrawStrength>0)
                {
                    Shoot(firearm,DrawStrength);
                    DrawStrength=0;
                }
            }
            else if (permissions.CanAttack && State.IsMelee) Swing(command.AttackHeld);
            if (beforeStamina != State.Stamina || beforeMagazine != State.Magazine || beforeReserve != State.ReserveAmmo || beforeReload != State.IsReloading || beforeSelected != State.Selected)
                Changed?.Invoke();
        }

        private void Shoot(WeaponDefinition firearm,float charge)
        {
            if(State.Magazine==0 || State.IsReloading) return;
            bool bow=Family==CityFirearm.Bow;
            bool handling=Module==CityModule.Handling;
            bool critical=cityCritical && Game.Progression.CityEconomy.Roll(citySeed,
                (cityShots+1).ToString(System.Globalization.CultureInfo.InvariantCulture),"critical",8)==0;
            var type=CityBossPractice ? DamageType.Normal : Module switch
            {
                CityModule.Fire=>DamageType.Fire, CityModule.Toxic=>DamageType.Toxic,
                CityModule.Piercing=>DamageType.Piercing, _=>DamageType.Normal
            };
            float damage=firearm.Damage*(critical?1.5f:1f)*(type==DamageType.Toxic?.8f:1f);
            if(bow) damage*=1+charge*(handling?2.75f:2);
            int pellets=Family==CityFirearm.Shotgun && !CityBossPractice ? 5 : 1;
            var spawner=(IProjectileSpawner)projectileSpawner;
            for(int i=0;i<pellets;i++)
            {
                float angle=i==0?0:((i+1)/2)*(i%2==1?-1:1)*(handling?4:7);
                if(Family==CityFirearm.Rifle) angle=((cityShots*7+4)%9-4)*(handling?.38f:1);
                Vector2 direction=Quaternion.Euler(0,0,angle)*aim;
                var request=new ProjectileSpawnRequest(transform.position,direction,firearm.ProjectileSpeed,
                    firearm.ProjectileLifetime,firearm.ProjectileRadius,hitMask,identity.ActorId,identity.Faction,
                    new DamagePacket(identity.ActorId,CityBossPractice?100f:damage,type,++attackId),bow);
                if(i==0)
                {
                    if(!State.TryFire(spawner,in request)) return;
                }
                else spawner.TrySpawn(in request);
            }
            cityShots++;
            Fired?.Invoke(this,transform.position);
        }

        private void Swing(bool held)
        {
            bool handling=Module==CityModule.Handling;
            if(Time.time>comboUntil) Combo=0;
            if(Windup>0)
            {
                Windup=Mathf.Max(0,Windup-Time.deltaTime);
                aim=hammerAim;
                if(Windup>0) return;
            }
            else if(!held) return;
            else if(Blade==CityBlade.Knife)
            {
                if(melee.TryAttack(State, transform.position, aim, identity.ActorId, identity.Faction, hitMask, ++attackId))
                    Struck?.Invoke();
                return;
            }
            else if(Blade==CityBlade.Hammer)
            {
                var heavy=MeleeWeaponDefinition.For(Blade);
                if(!State.TrySwing(heavy.Cost,heavy.Interval)) return;
                Windup=.36f;
                hammerAim=aim;
                return;
            }
            else
            {
                var next=MeleeWeaponDefinition.For(Blade,Combo==2);
                if(!State.TrySwing(next.Cost,next.Interval*(handling?.8f:1))) return;
                Combo=Combo%3+1;
                comboUntil=Time.time+.75f;
                if(Combo==3 && motor.Permissions.CanMove) motor.BeginKnockback(aim,.38f,.085f);
            }
            var spec=MeleeWeaponDefinition.For(Blade,Combo==3);
            float amount=spec.Damage*State.ProgressionKnifeDamageMultiplier;
            if(Blade==CityBlade.Katana && cityCritical &&
                Game.Progression.CityEconomy.Roll(citySeed,(++bladeSwings).ToString(System.Globalization.CultureInfo.InvariantCulture),"blade",5)==0) amount*=1.5f;
            melee.Swing(transform.position,aim,identity.ActorId,identity.Faction,hitMask,++attackId,
                amount,spec.Range,spec.Arc,Blade==CityBlade.Hammer?(handling?.85f:.55f):0);
            Struck?.Invoke();
        }
    }
}
