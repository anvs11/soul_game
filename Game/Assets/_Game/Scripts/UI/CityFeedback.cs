using Game.Actors;
using Game.Combat;
using Game.AI;
using Game.Contracts;
using Game.Core;
using Game.Input;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal enum CityCue { Hit, Hurt, Empty, Reload, Pickup, Warning, Victory, Evacuation, Siren, Ice, Flock, Sludge, Twang, Scatter, Rifle, Sidearm, Burst, Carbine, Slice, Steel, Thud }

    internal sealed class CityFeedback : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private static readonly AudioClip[] Clips = new AudioClip[(int)CityCue.Thud+1];
        private readonly double[] nextCue = new double[Clips.Length];
        private AudioSource source;
        private PlayerCombatFacade hero;
        private ActorMotor2D motor;
        private WeaponController weapon;
        private void Shot(WeaponController who,Vector2 point)
        {
            if(who!=weapon) return;
            Play(who.Family switch
            {
                CityFirearm.Bow=>CityCue.Twang,CityFirearm.Shotgun=>CityCue.Scatter,
                CityFirearm.Rifle=>CityCue.Rifle,CityFirearm.Carbine=>CityCue.Carbine,
                CityFirearm.SubmachineGun=>CityCue.Burst,_=>CityCue.Sidearm
            },.075);
        }
        private void Swing()
        {
            if(weapon.Blade==CityBlade.Knife) Play(CityCue.Slice);
            if(weapon.Blade==CityBlade.Katana) Play(CityCue.Steel);
            if(weapon.Blade==CityBlade.Hammer) Play(CityCue.Thud);
        }
        private CombatSnapshot previous;
        private Image resultFade;
        private float fadeRemaining;

        internal void Bind(PlayerCombatFacade player)
        {
            hero = player;
            weapon=hero.GetComponent<WeaponController>();
            if(weapon!=null) weapon.Struck+=Swing;
            WeaponController.Fired+=Shot;
            if (!Application.isBatchMode && Camera.main != null && FindFirstObjectByType<AudioListener>() == null)
                Camera.main.gameObject.AddComponent<AudioListener>();
            motor = hero.GetComponent<ActorMotor2D>();
            previous = hero.ReadSnapshot();
            hero.Changed += OnCombatChanged;
            motor.CommandSampled += OnCommand;
            DamageReceiver.Hit += OnHit;
            EliteEnemy.WarningStarted += OnWarning;
        }

        private void OnCombatChanged(CombatSnapshot snapshot)
        {
            if (snapshot.IsReloading && !previous.IsReloading) Play(CityCue.Reload);
            previous = snapshot;
        }

        private void OnCommand(PlayerCommand command)
        {
            if (Time.timeScale <= 0 || !motor.Permissions.CanAttack || !command.AttackHeld) return;
            if (!previous.IsDead && !previous.IsMelee && previous.Magazine == 0 && previous.ReserveAmmo == 0)
                Play(CityCue.Empty, .37);
        }

        private void OnHit(DamageReceiver target)
        {
            if (target.gameObject.scene != gameObject.scene) return;
            Play(target.gameObject == hero.gameObject ? CityCue.Hurt : CityCue.Hit, .12);
        }

        private void OnWarning(EliteEnemy elite)
        {
            if (elite.gameObject.scene != gameObject.scene) return;
            Play(elite is CityHeavyBoss boss ? (CityCue)((int)CityCue.Siren+boss.District) : CityCue.Warning,.28);
        }

        internal void Play(CityCue cue, double spacing = .10)
        {
            if (Application.isBatchMode) return;
            int index = (int)cue;
            double now = Time.unscaledTimeAsDouble;
            if (now < nextCue[index]) return;
            nextCue[index] = now + spacing;
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.volume = .50f;
            }
            if (Clips[index] == null) Clips[index] = CreateCue(cue);
            source.PlayOneShot(Clips[index],cue==CityCue.Hit?.38f:cue>=CityCue.Twang?.58f:1f);
        }

        internal void ShowResult(RunOutcome outcome, RectTransform canvas)
        {
            if (outcome == RunOutcome.Victory) { Play(CityCue.Victory); return; }
            if (outcome != RunOutcome.Defeat) return;
            Play(CityCue.Evacuation);
            var layer = new GameObject("Затемнение эвакуации", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            resultFade = layer.GetComponent<Image>();
            resultFade.color = Color.black;
            fadeRemaining = .9f;
        }

        private void Update()
        {
            if (resultFade == null) return;
            fadeRemaining -= Time.unscaledDeltaTime;
            resultFade.color = new Color(0, 0, 0, Mathf.Clamp01(fadeRemaining / .68f));
            if (fadeRemaining <= 0) Destroy(resultFade.gameObject);
        }

        private static AudioClip CreateCue(CityCue cue)
        {
            var (seconds, low, high, noise, beats) = cue switch
            {
                CityCue.Slice => (.11f,1210f,420f,.62f,1),
                CityCue.Sidearm => (.14f,370f,93f,.58f,1),
                CityCue.Burst => (.085f,440f,130f,.68f,1),
                CityCue.Carbine => (.21f,195f,51f,.51f,1),
                CityCue.Twang => (.22f,640f,175f,.13f,1),
                CityCue.Scatter => (.28f,132f,38f,.76f,1),
                CityCue.Rifle => (.10f,250f,84f,.72f,1),
                CityCue.Steel => (.15f,1840f,640f,.46f,1),
                CityCue.Thud => (.25f,125f,38f,.4f,1),
                CityCue.Hit => (.12f, 165f, 75f, .65f, 1),
                CityCue.Hurt => (.23f, 91f, 45f, .34f, 1),
                CityCue.Empty => (.09f, 1250f, 240f, .78f, 1),
                CityCue.Reload => (.32f, 430f, 370f, .70f, 3),
                CityCue.Pickup => (.22f, 580f, 1080f, .02f, 2),
                CityCue.Siren => (.52f, 340f, 690f, .05f, 2),
                CityCue.Ice => (.42f, 1720f, 850f, .21f, 3),
                CityCue.Flock => (.64f, 810f, 290f, .56f, 3),
                CityCue.Sludge => (.72f, 145f, 48f, .32f, 2),
                CityCue.Warning => (.46f, 420f, 285f, .08f, 2),
                CityCue.Victory => (.74f, 392f, 782f, .02f, 4),
                _ => (.91f, 55f, 113f, .22f, 1)
            };
            var samples = new float[Mathf.CeilToInt(seconds * SampleRate)];
            uint random = 8;
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / samples.Length;
                float note = Mathf.Floor(time * beats) / Mathf.Max(1, beats - 1);
                float frequency = Mathf.Lerp(low, high, beats > 1 ? note : time);
                phase += frequency * (2f * Mathf.PI / SampleRate);
                random = unchecked(random * 1664525 + 1013904223);
                float texture = ((random >> 16) / 32768f - 1f) * noise;
                float pulse = 1f - time * beats % 1f;
                float envelope = Mathf.Min(i / 112f, 1f) * (1f - time) * Mathf.Lerp(.3f, 1f, pulse);
                samples[i] = .36f * envelope * (Mathf.Sin(phase) * (1f - noise) +
                    .25f * Mathf.Sin(phase * 2) + texture);
            }
            var clip = AudioClip.Create("City " + cue, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (hero != null) hero.Changed -= OnCombatChanged;
            if (motor != null) motor.CommandSampled -= OnCommand;
            WeaponController.Fired-=Shot;
            if(weapon!=null) weapon.Struck-=Swing;
            DamageReceiver.Hit -= OnHit;
            EliteEnemy.WarningStarted -= OnWarning;
        }
    }
}
