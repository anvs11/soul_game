#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Linq;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.StreetMap
{
    // One record per active encounter. Does not read or modify the persistent profile.
    internal sealed class CityCombatReport : MonoBehaviour
    {
        private StreetMapScreen map;
        private RunCoordinator run;
        private CityHeavyBoss boss;
        private RoomController active;
        private DamageReceiver health;
        private PlayerDodgeController dodge;
        private float start, lost, initial, ready;
        private int shots;
        private CityCombatMetricsCollector metrics;
        private WeaponController weapon;
        internal string LastMetricsFile { get; private set; }
        internal string ScenarioKind { get; set; }

        internal void Bind(StreetMapScreen screen,RunCoordinator coordinator,CityHeavyBoss heavy)
        {
            map=screen;
            run=coordinator;
            boss=heavy;
            health=map.Player.GetComponent<DamageReceiver>();
            weapon=map.Player.GetComponent<WeaponController>();
            ScenarioKind=Game.Diagnostics.CityVisualDiagnostics.TryGetResultsRoot(out _)?"automatedDiagnostic":"manual";
            foreach(var room in map.Rooms)
            {
                room.Materialized+=Spawn;
                room.EnemyDefeated+=Kill;
            }
            Projectile.FlightObserved+=Flight;
            WeaponRuntimeState.StaminaSpent+=Spent;
            dodge=map.Player.GetComponent<PlayerDodgeController>();
            health.DamageApplied += Damage;
            WeaponController.Fired += Fired;
            foreach (var room in map.Rooms) room.Cleared += Clear;
        }

        private void Spawn(RoomController room,string id)
        {
            Observe();
            if(active==room)metrics?.Spawn(id,Time.time);
        }

        private void Kill(RoomController room,string id,string type,Vector2 point)
        {
            if(active==room)metrics?.Kill(id,Time.time);
        }

        private void Flight(Projectile projectile,int owner,bool? contact)
        {
            if(projectile.gameObject.scene==gameObject.scene)metrics?.Flight(projectile,owner,contact);
        }

        private void Spent(WeaponRuntimeState state,float cost)
        {
            if(metrics!=null && weapon.State==state)
            {
                metrics.Equipped(weapon);
                metrics.Data.staminaSpent+=cost;
            }
        }

        private void Observe()
        {
            if (active!=null || map==null || health==null) return;
            foreach (var room in map.Rooms)
            {
                if (!room.State.IsActive) continue;
                active=room;
                start=Time.time;
                initial=health.Health+health.Armor;
                lost=ready=shots=0;
                if(run.CurrentRequest.IsFullCity && run.CurrentRequest.PracticeBossDistrict==null &&
                    run.CurrentRequest.VisualPreview==CityVisualPreview.None && weapon!=null && !weapon.CityBossPractice)
                {
                    bool heavy=room.State.Plan.Waves.SelectMany(w=>w.Spawns).Any(s=>s.EnemyTypeId==Game.Encounters.EnemyTypes.HeavyBoss);
                    metrics=new CityCombatMetricsCollector(run.CurrentRequest.Seed,run.CitySegmentId,room.RoomId,
                        ScenarioKind,health.GetComponent<ActorIdentity>().ActorId,heavy,start);
                    metrics.Equipped(weapon);
                }
                break;
            }
        }

        private void FixedUpdate()
        {
            Observe();
            if (active!=null && dodge!=null && dodge.CooldownRemaining<=0) ready+=Time.fixedDeltaTime;
        }
        private void Damage(DamageResult result)
        {
            Observe();
            if (active==null) return;
            lost+=result.HealthLost+result.ArmorLost;
            if (result.Killed) Finish("death source="+health.LastSource);
        }
        private void Fired(WeaponController sender,Vector2 point)
        {
            Observe();
            if (active!=null && sender.gameObject==health.gameObject)
            {
                shots++;
                metrics?.Equipped(sender);
            }
        }
        private void Clear(RoomController room)
        {
            if (room==active) Finish("cleared");
        }
        private void Finish(string reason)
        {
            var roster=string.Join(",",active.State.Plan.Waves.SelectMany(w=>w.Spawns).Select(s=>s.EnemyTypeId));
            int adds=active.SlimeCount+(boss!=null && boss.isActiveAndEnabled ? boss.Reinforcements : 0);
            string segment=run.CurrentRequest.PracticeBossDistrict is int district ? $"practice-{district+1}-5" : run.CitySegmentId;
            Debug.Log($"CITY combat seed={run.CurrentRequest.Seed} segment={segment} room={active.RoomId} " +
                $"roster={roster} summons={adds} seconds={Time.time-start:F2} damage={lost} shots={shots} " +
                $"restored={health.Health+health.Armor-initial+lost} dodgeReadySeconds={Mathf.Min(ready,Time.time-start):F2} result={reason}");
            SaveMetrics(reason.StartsWith("death")?"death":reason);
            active=null;
        }

        internal void SaveMetrics(string outcome)
        {
            if(metrics==null)return;
            var finished=metrics;
            metrics=null;
            string json=finished.Complete(Time.time,outcome,lost,shots,outcome=="death"?1:0);
            try { LastMetricsFile=finished.Save(json); }
            catch(System.Exception e) { Debug.LogWarning("CITY metrics "+e.Message); }
        }
        private void OnDisable()
        {
            Projectile.FlightObserved-=Flight;
            WeaponRuntimeState.StaminaSpent-=Spent;
            SaveMetrics("interrupted");
            if(map!=null)foreach(var room in map.Rooms)if(room!=null)
            {
                room.Materialized-=Spawn;
                room.EnemyDefeated-=Kill;
            }
            WeaponController.Fired -= Fired;
            if (health!=null) health.DamageApplied -= Damage;
            if (map!=null) foreach (var room in map.Rooms) if (room!=null) room.Cleared -= Clear;
        }
    }
}
#endif
