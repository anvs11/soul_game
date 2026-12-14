using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Combat;
using Game.Core;
using Game.Progression;
using Game.UI;
using UnityEngine;

namespace Game.StreetMap
{
    public sealed partial class Stage5PreviewController
    {
        private CityProgressionSession city;
        private readonly Queue<ProgressionCheckpoint> awaitingSave = new();
        private long actionIndex;
        private GameObject marketCheckout;
        public bool HasPendingCheckpoint => awaitingSave.Count > 0;
        private ProgressionSnapshot CitySnapshot => city.Snapshot;

        private void ConnectCity()
        {
            city = run.CityRuntime.Session;
            if (!run.PlayerTransfer.HasValue)
                run.CityPistolUpgrade = CitySnapshot.Run.StartingWeaponId == "pistol-city";
            BindFirearmIdentity();
            var weapon = hero.GetComponent<WeaponController>();
            weapon.Loadout=run.Evolution;
            if (run.Evolution!=null || run.CityWeapon != CityFirearm.Pistol || run.CityPistolUpgrade)
                weapon.EquipCityFirearm(run.CityWeapon, run.CityPistolUpgrade);
            weapon.SetBlade(run.CityMelee);
            weapon.Module=run.ArsenalModule;
            if (run.CurrentRequest.IsFullCity)
                weapon.EnableCityCriticals(unchecked(run.CurrentRequest.Seed + run.CitySegmentIndex * 1249));
            if (run.PlayerTransfer.HasValue) hero.RestoreForEncounter(run.PlayerTransfer.Value);
            city.BindCombat(hero);
            foreach (var npc in CitySnapshot.Run.Npcs)
            {
                if (npc.Point.StageId != run.CitySegmentId) continue;
                bool broker = npc.Kind == ProgressionNpcKind.WeaponDealer;
                if (!broker && npc.Kind != ProgressionNpcKind.BottleDealer) continue;
                Vector2 road = broker ? BrokerRoad : DealerRoad;
                bool? verticalDoor = null;
                if (screen.Layout != null)
                {
                    var passage = screen.Layout.Passages[broker ? 1 : 2];
                    var corridor = passage.Bounds;
                    bool vertical = screen.MapRooms[passage.From].Center.x == screen.MapRooms[passage.To].Center.x;
                    verticalDoor = vertical;
                    road = corridor.center - (vertical ? Vector2.right : Vector2.up) * 1.35f;
                }
                float interiorX = screen.Layout == null ? 112 : screen.WorldCameraBounds.xMax + 28;
                var interior = new Vector2(interiorX + (broker ? 0 : 24), -28);
                AddStop(broker ? PreviewNpc.Broker : PreviewNpc.Dealer, npc.Point.PointId, road, interior, npc.PriceCoins, verticalDoor);
            }
        }

        private void BindFirearmIdentity()
        {
            string ranged = run.CityWeapon == CityFirearm.Pistol ? "/firearm" : "/firearm/" + run.CityWeapon;
            string blade=run.CityMelee==CityBlade.Knife?"/blade":"/blade/"+run.CityMelee;
            hero.BindProgressionWeaponIds(run.RunId + ranged, run.RunId + blade);
        }

        internal void EquipBlade(CityBlade value)
        {
            run.CityMelee=value;
            hero.GetComponent<WeaponController>().SetBlade(value);
            BindFirearmIdentity();
            city.BindCombat(hero);
        }

        internal void EquipCityFirearm(CityFirearm family, bool cityPistol, int? magazine, int? reserve)
        {
            hero.GetComponent<WeaponController>().EquipCityFirearm(family, cityPistol, magazine, reserve);
            run.CityWeapon = family;
            run.CityPistolUpgrade = cityPistol;
            BindFirearmIdentity();
            city.BindCombat(hero);
        }

        private ProgressionCommandKey Key(string id) => new(run.RunId, id);
        private ProgressionCommandKey Attempt(string operation) => Key(run.CitySegmentId + "/" + operation + "/" + ++actionIndex);

        private ProgressionCheckpoint Checkpoint(string room) =>
            new(run.CitySegmentId, room, run.CitySegmentIndex * 4 + Array.FindIndex(screen.Rooms, candidate => candidate.RoomId == room));

        internal void AddMarketCheckout()
        {
            Vector2 origin = MapRooms[1].Center + new Vector2(5.5f, -4.65f);
            for (int lane = -1; lane <= 1; ++lane)
            {
                Vector2 point = origin + Vector2.right * (lane * 1.55f);
                Tile("Касса", point, new Vector2(1.23f,.56f), new Color(.39f,.51f,.47f), 1);
                Tile("Кассовый терминал", point + Vector2.right * .39f, new Vector2(.31f,.47f), new Color(.17f,.26f,.29f), 2);
            }
            marketCheckout = Outline("Обводка кассы", origin, new Vector2(1.23f,.57f));
            marketCheckout.SetActive(false);
        }

        private bool AtMarketCheckout() => marketCheckout != null && marketCheckout.activeSelf &&
            Near(marketCheckout.transform.position, 1.05f);

        private bool TrySearchMarketCheckout()
        {
            if (!AtMarketCheckout()) return false;
            var result = city.CollectMarketRegister(Key("2-1/register"), Checkpoint("combat_a"));
            if (result.Failure == ProgressionFailure.None)
            {
                marketCheckout.SetActive(false);
                notice = "В кассе · 2 монеты";
                screen.Feedback?.Play(CityCue.Pickup);
            }
            return true;
        }

        private void ReadDeath(string room, string spawn, string type, out int ammo, out int coins, out int crystals,
            out string ammoId, out string coinId, out string crystalId)
        {
            ammo = coins = crystals = 0;
            ammoId = coinId = crystalId = null;
            var result = city.ConfirmEnemyDeath(Key("death/" + spawn), Checkpoint(room), spawn, type);
            if (result.Status != ProgressionStatus.Applied) return;
            foreach (var drop in result.Snapshot.Run.Loot)
            {
                if (drop.SpawnId != spawn) continue;
                switch (drop.Kind)
                {
                    case ProgressionLootKind.Ammo: ammo = drop.Remaining; ammoId = drop.PickupId; break;
                    case ProgressionLootKind.Coins: coins = drop.Remaining; coinId = drop.PickupId; break;
                    case ProgressionLootKind.Crystals: crystals = drop.Remaining; crystalId = drop.PickupId; break;
                }
            }
        }

        private bool CollectCurrency(string id)
        {
            var result = city.CollectLoot(Key("currency/" + id), id);
            return result.Failure == ProgressionFailure.None ||
                result.Failure == ProgressionFailure.AlreadyConsumed;
        }

        private int CollectAmmo(BodyLoot corpse)
        {
            if (corpse.Ammo <= 0 || run.CityWeapon != CityFirearm.Pistol) return 0;
            if (city == null) return hero.TryAddReserve(corpse.Ammo);
            var result = city.CollectLoot(Attempt("ammo"), corpse.AmmoId);
            if (result.Failure != ProgressionFailure.None) return 0;
            int remaining = result.Snapshot.Run.Loot.FirstOrDefault(item => item.PickupId == corpse.AmmoId).Remaining;
            return corpse.Ammo - remaining;
        }

        private float ApplySupply(string id, ProgressionSupplyKind kind, int amount)
        {
            if (city == null) return kind == ProgressionSupplyKind.Armor ? hero.TryRepair(amount) : hero.TryHeal(amount);
            var before = hero.ReadSnapshot();
            var result = city.CollectSupply(Attempt("supply"), run.CitySegmentId + "/" + id, kind, amount);
            if (result.Failure != ProgressionFailure.None) return 0;
            screen.Feedback?.Play(CityCue.Pickup);
            var after = hero.ReadSnapshot();
            return kind == ProgressionSupplyKind.Armor ? after.Armor - before.Armor : after.Health - before.Health;
        }

        public bool RetryCheckpoint()
        {
            if (!HasPendingCheckpoint) return false;
            while (awaitingSave.Count > 0)
            {
                var checkpoint = awaitingSave.Peek();
                var result = city.ClearCheckpoint(Key("clear/" + checkpoint.StageId + "/" + checkpoint.RoomId), checkpoint);
                if (result.Failure != ProgressionFailure.None)
                {
                    notice = Stage5Runtime.Describe(result.Failure);
                    return true;
                }
                awaitingSave.Dequeue();
                RemoveRoomCrystals(checkpoint.RoomId);
                if (marketCheckout != null && checkpoint.RoomId == "combat_a") marketCheckout.SetActive(true);
                notice = null;
            }
            return true;
        }

        private ProgressionNpcSnapshot FindNpc(Stop stop) =>
            CitySnapshot.Run.Npcs.First(npc => npc.Point.PointId == stop.Id);

        private void UpdateCityStop(Stop stop)
        {
            var npc = FindNpc(stop);
            if (npc.State == ProgressionNpcState.Working)
            {
                stop.Remaining = (float)Math.Max(0, npc.ReadyAtGameTime.GetValueOrDefault() - Time.timeAsDouble);
                if (stop.Remaining <= 0)
                    npc = city.CompleteNpcService(Key("ready/" + npc.NpcId), stop.Id, npc.NpcId, npc.OfferId)
                        .Snapshot.Run.Npcs.First(value => value.NpcId == npc.NpcId);
            }
            stop.Melee = npc.ItemDefinitionId == "blade-sharpening";
            if (npc.State == ProgressionNpcState.ItemAvailable && stop.State != Deal.Ready) Ready(stop);
            else if (npc.State == ProgressionNpcState.Working) stop.State = Deal.Working;
            else if (npc.State == ProgressionNpcState.ItemUsed) stop.State = Deal.Collected;
        }

        private bool BuyCityOffer(Stop stop)
        {
            var npc = FindNpc(stop);
            var result = city.BuyNpcOffer(Attempt("buy"), stop.Id, npc.NpcId, npc.OfferId,
                stop.Kind == PreviewNpc.Broker ? hero.EquippedWeaponId : null);
            if (result.Failure != ProgressionFailure.None)
            {
                notice = Stage5Runtime.Describe(result.Failure);
                return false;
            }
            UpdateCityStop(stop);
            return true;
        }

        private bool UseCityReward(Stop stop)
        {
            var npc = FindNpc(stop);
            var result = stop.Kind == PreviewNpc.Dealer
                ? city.DrinkBottle(Key("drink/" + npc.ItemId), npc.ItemId)
                : city.ApplyWeaponModule(Attempt("equip"), npc.ItemId, hero.EquippedWeaponId);
            if (result.Failure == ProgressionFailure.None) return true;
            notice = Stage5Runtime.Describe(result.Failure);
            return false;
        }

        private string CityEffects(ProgressionRunSnapshot current)
        {
            if (current == null) return "";
            var labels = current.ActiveBottleEffects.Select(effect =>
                effect.Kind == ProgressionEffectKind.Beneficial ? "Колба: скорость ×1,2" : "Колба: скорость ×0,8");
            return string.Join(" · ", labels.Concat(stops.Where(stop => stop.Kind == PreviewNpc.Broker &&
                stop.State == Deal.Collected).Select(stop => stop.RewardTitle)));
        }
    }
}
