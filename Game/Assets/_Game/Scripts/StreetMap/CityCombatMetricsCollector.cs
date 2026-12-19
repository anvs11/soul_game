#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Diagnostics;
using UnityEngine;

namespace Game.StreetMap
{
    // One instance per room. Hit = contact with an eligible receiver, including blocked damage.
    internal sealed class CityCombatMetricsCollector
    {
        [Serializable]
        internal sealed class RoomRecord
        {
            public string scenarioKind, segment, room, outcome, weapon, tier, specialization, module;
            public int seed, ammoSpent, hits, misses, inFlight, deaths;
            public float roomSeconds, bossFightSeconds = -1, damageTaken, staminaSpent;
            public List<float> enemyKillSeconds = new();
            public List<string> enemyIds = new();
            public List<string> loadouts = new();
        }

        internal readonly RoomRecord Data;
        private readonly float start;
        private readonly bool boss;
        private readonly Dictionary<string,float> spawned = new();
        private readonly HashSet<Projectile> flying = new();
        private readonly int actor;

        internal CityCombatMetricsCollector(int seed,string segment,string room,string kind,int actor,bool boss,float start)
        {
            Data = new RoomRecord { seed=seed,segment=segment,room=room,scenarioKind=kind };
            this.actor=actor;
            this.boss=boss;
            this.start=start;
        }

        internal void Equipped(WeaponController weapon)
        {
            var family=weapon.ActiveFamily;
            var tier=weapon.Loadout?[family] ?? CityTier.I;
            string name=family==CityFamily.Pistol && weapon.UrbanPistol ? "UrbanPistol" : family.ToString();
            string module=weapon.Effective.Module.ToString();
            string level=tier==CityTier.I?"I":tier==CityTier.II?"II":"III";
            string branch=level=="III"?tier.ToString():"none";
            string key=name+"/"+level+"/"+branch+"/"+module;
            var list=Data.loadouts;
            if(list.Count>0 && list[list.Count-1]==key)return;
            list.Add(key);
            Data.weapon=name;
            Data.tier=level;
            Data.specialization=branch;
            Data.module=module;
        }

        internal void Spawn(string id,float now) => spawned[id]=now;
        internal void Kill(string id,float now)
        {
            Data.enemyIds.Add(id);
            Data.enemyKillSeconds.Add(now-(spawned.TryGetValue(id,out var at)?at:start));
            spawned.Remove(id);
        }

        internal void Flight(Projectile projectile,int owner,bool? contact)
        {
            if(owner!=actor)return;
            if(!contact.HasValue) flying.Add(projectile);
            else if(flying.Remove(projectile))
            {
                if(contact.Value) Data.hits++;
                else Data.misses++;
            }
        }

        internal string Complete(float now,string outcome,float damage,int ammo,int deaths)
        {
            Data.roomSeconds=now-start;
            if(boss)Data.bossFightSeconds=Data.roomSeconds;
            Data.inFlight=flying.Count;
            Data.outcome=outcome;
            Data.damageTaken=damage;
            Data.ammoSpent=ammo;
            Data.deaths=deaths;
            return JsonUtility.ToJson(Data,true);
        }

        internal string Save(string json)
        {
            string root=Path.Combine(CityVisualDiagnostics.ResultsRoot(),"metrics",CityVisualDiagnostics.RunId);
            Directory.CreateDirectory(root);
            string file=Path.Combine(root,CityVisualDiagnostics.Sanitize($"{Data.seed}-{Data.segment}-{Data.room}")+"-"+Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(file,json);
            return file;
        }
    }
}
#endif
