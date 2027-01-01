using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;
using Apex.Vehicle;
using Apex.Progression;

namespace Apex.Garage
{
    /// <summary>
    /// Garage logic: roster, ownership, selection, purchase, upgrades.
    /// UI-agnostic (events + queries); the 3D showcase subscribes to events.
    /// </summary>
    public class GarageManager : Singleton<GarageManager>
    {
        [SerializeField] private List<VehicleData> _roster = new List<VehicleData>();

        public event Action<OwnedVehicleData, VehicleData> SelectionChanged;
        public event Action<OwnedVehicleData> GarageChanged;

        public IReadOnlyList<VehicleData> Roster => _roster;

        private void Start()
        {
            var selected = GetSelected();
            if (selected.Key != null)
                SelectionChanged?.Invoke(selected.Key, selected.Value);
        }

        public void SetRoster(List<VehicleData> roster) => _roster = roster ?? new List<VehicleData>();

        public VehicleData FindSpec(string vehicleId)
            => _roster.Find(v => v != null && v.VehicleId == vehicleId);

        public OwnedVehicleData FindOwned(string vehicleId)
            => SaveSystem.Data.Garage.Owned.Find(o => o.VehicleId == vehicleId);

        public KeyValuePair<OwnedVehicleData, VehicleData> GetSelected()
        {
            var g = SaveSystem.Data.Garage;
            var owned = FindOwned(g.SelectedVehicleId) ?? (g.Owned.Count > 0 ? g.Owned[0] : null);
            var spec = owned != null ? FindSpec(owned.VehicleId) : null;
            return new KeyValuePair<OwnedVehicleData, VehicleData>(owned, spec);
        }

        public bool Select(string vehicleId)
        {
            var owned = FindOwned(vehicleId);
            var spec = FindSpec(vehicleId);
            if (owned == null || spec == null) return false;
            foreach (var o in SaveSystem.Data.Garage.Owned) o.IsSelected = false;
            owned.IsSelected = true;
            SaveSystem.Data.Garage.SelectedVehicleId = vehicleId;
            SaveSystem.Save();
            SelectionChanged?.Invoke(owned, spec);
            return true;
        }

        public bool Purchase(string vehicleId)
        {
            var spec = FindSpec(vehicleId);
            if (spec == null || FindOwned(vehicleId) != null) return false;
            if (SaveSystem.Data.Profile.Level < spec.UnlockLevel) return false;
            var prog = ProgressionManager.Instance;
            if (prog == null || !prog.SpendCredits(spec.PriceCredits)) return false;
            var owned = new OwnedVehicleData { VehicleId = vehicleId };
            SaveSystem.Data.Garage.Owned.Add(owned);
            SaveSystem.Save();
            prog.Unlock("COLLECTOR_5");
            GarageChanged?.Invoke(owned);
            return true;
        }

        public int GetUpgradeLevel(OwnedVehicleData owned, string category)
        {
            switch (category)
            {
                case "engine": return owned.Engine;
                case "turbo": return owned.Turbo;
                case "transmission": return owned.Transmission;
                case "tyres": return owned.Tyres;
                case "suspension": return owned.Suspension;
                case "brakes": return owned.Brakes;
                case "nitro": return owned.Nitro;
                default: return 0;
            }
        }

        public bool BuyUpgrade(string vehicleId, string category)
        {
            var owned = FindOwned(vehicleId);
            if (owned == null) return false;
            int lvl = GetUpgradeLevel(owned, category);
            if (lvl >= 5) return false;
            int cost = RewardsCalculator.UpgradeCost(category, lvl + 1);
            var prog = ProgressionManager.Instance;
            if (prog == null || !prog.SpendCredits(cost)) return false;
            switch (category)
            {
                case "engine": owned.Engine++; break;
                case "turbo": owned.Turbo++; break;
                case "transmission": owned.Transmission++; break;
                case "tyres": owned.Tyres++; break;
                case "suspension": owned.Suspension++; break;
                case "brakes": owned.Brakes++; break;
                case "nitro": owned.Nitro++; break;
                default: return false;
            }
            SaveSystem.Save();
            GarageChanged?.Invoke(owned);
            return true;
        }

        /// <summary>Applies owned upgrade levels onto a spawned car controller.</summary>
        public static void ApplyUpgradesToCar(VehicleController car, OwnedVehicleData owned)
        {
            if (car == null || owned == null) return;
            car.LvlEngine = owned.Engine;
            car.LvlTurbo = owned.Turbo;
            car.LvlTransmission = owned.Transmission;
            car.LvlTyres = owned.Tyres;
            car.LvlSuspension = owned.Suspension;
            car.LvlBrakes = owned.Brakes;
            car.LvlNitro = owned.Nitro;
            car.RecomputeUpgrades();
            if (car.Nitro != null && car.Data != null)
                car.Nitro.Configure(car.Data, owned.Nitro);
        }

        /// <summary>0..1 normalized stat bars for UI: top speed, accel, grip, nitro, brakes.</summary>
        public static float[] StatBars(VehicleData spec, OwnedVehicleData owned)
        {
            float eng = owned != null ? 1f + spec.EngineAccelPerLevel * owned.Engine : 1f;
            float tyre = owned != null ? 1f + spec.TyreGripPerLevel * owned.Tyres : 1f;
            float nitro = owned != null ? 1f + spec.NitroCapacityPerLevel * owned.Nitro : 1f;
            return new float[]
            {
                Mathf.Clamp01((spec.TopSpeedKmh - 180f) / 180f),
                Mathf.Clamp01((8f - spec.ZeroToHundredSec) / 6f) * Mathf.Clamp01(eng - 0.8f + 0.8f),
                Mathf.Clamp01((spec.RearGrip * tyre - 6f) / 6f),
                Mathf.Clamp01((spec.NitroCapacity * nitro - 80f) / 80f),
                Mathf.Clamp01((spec.BrakePower - 15000f) / 15000f),
            };
        }
    }
}
