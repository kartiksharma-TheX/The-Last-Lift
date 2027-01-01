using System.Collections.Generic;
using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Runtime lookup for all VehicleData. Generated into Resources by
    /// DataImporter so players (not just the editor) can resolve cars by id.
    /// </summary>
    [CreateAssetMenu(menuName = "APEX/Vehicle Database", fileName = "VehicleDatabase")]
    public class VehicleDatabase : ScriptableObject
    {
        public List<VehicleData> Vehicles = new List<VehicleData>();

        public VehicleData Find(string vehicleId)
            => Vehicles.Find(v => v != null && v.VehicleId == vehicleId);

        public static VehicleDatabase Load()
            => Resources.Load<VehicleDatabase>("VehicleDatabase");
    }
}
