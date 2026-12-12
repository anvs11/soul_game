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

        internal void Bind(StreetMapScreen screen,RunCoordinator coordinator,CityHeavyBoss heavy)
        {
            map=screen;
            run=coordinator;
            boss=heavy;
            health=map.Player.GetComponent<DamageReceiver>();
            dodge=map.Player.GetComponent<PlayerDodgeController>();
            health.DamageApplied += Damage;
            WeaponController.Fired += Fired;
            foreach (var room in map.Rooms) room.Cleared += Clear;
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
            if (active!=null && sender.gameObject==health.gameObject) shots++;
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
            active=null;
        }
        private void OnDisable()
        {
            WeaponController.Fired -= Fired;
            if (health!=null) health.DamageApplied -= Damage;
            if (map!=null) foreach (var room in map.Rooms) if (room!=null) room.Cleared -= Clear;
        }
    }
}
#endif
