using UnityEngine;
using Apex.Core;

namespace Apex.Vehicle
{
    /// <summary>
    /// Nitro: meter, burn, recharge (drift/air/near-miss/pickup), perfect-nitro
    /// timing window, full-meter shockwave. Same component for player and AI.
    /// Pure math + events; FX/audio/camera subscribe to the events.
    /// </summary>
    public class NitroSystem : MonoBehaviour
    {
        [SerializeField] private VehicleData _data;

        public int RacerIndex { get; set; }
        public float Capacity { get; private set; } = 100f;
        public float Amount { get; private set; } = 60f;
        public bool IsBurning { get; private set; }
        public bool IsShockwave { get; private set; }
        public float CurrentMultiplier { get; private set; } = 1f;
        public float Normalized => Capacity <= 0f ? 0f : Amount / Capacity;

        private float _burnRate;
        private float _powerMult = 1.55f;
        private float _activationTime = -10f;
        private float _perfectWindow = 0.6f;
        private bool _perfectActive;
        private float _perfectTimeLeft;
        private float _shockwaveLeft;

        public void Configure(VehicleData data, int nitroUpgradeLevel)
        {
            _data = data;
            float lvl = 1f + data.NitroCapacityPerLevel * nitroUpgradeLevel;
            Capacity = data.NitroCapacity * lvl;
            _burnRate = data.NitroBurnPerSec;
            _powerMult = data.NitroPowerMultiplier * (1f + data.TurboNitroPerLevel * nitroUpgradeLevel);
            _perfectWindow = data.PerfectNitroWindow;
            Amount = Mathf.Min(Amount <= 0f ? 60f : Amount, Capacity);
        }

        /// <summary>
        /// Returns false if there is nothing to burn.
        /// Call again inside the perfect window to trigger perfect nitro.
        /// </summary>
        public bool Activate()
        {
            if (IsBurning)
            {
                if (!_perfectActive && Time.time - _activationTime <= _perfectWindow && Amount > 1f)
                {
                    _perfectActive = true;
                    _perfectTimeLeft = 1.6f;
                    EventBus.Publish(new NitroEvent { RacerIndex = RacerIndex, Active = true, IsShockwave = false });
                }
                return true;
            }
            if (Amount <= 0.5f) return false;
            IsBurning = true;
            IsShockwave = false;
            _activationTime = Time.time;
            _perfectActive = false;
            EventBus.Publish(new NitroEvent { RacerIndex = RacerIndex, Active = true, IsShockwave = false });
            return true;
        }

        public bool TryShockwave()
        {
            if (_data == null || IsShockwave) return false;
            if (Normalized < 0.999f) return false;
            IsBurning = true;
            IsShockwave = true;
            _shockwaveLeft = _data.ShockwaveDuration;
            Amount = 0f; // full meter consumed
            EventBus.Publish(new NitroEvent { RacerIndex = RacerIndex, Active = true, IsShockwave = true });
            return true;
        }

        public void Release()
        {
            if (!IsBurning || IsShockwave) return; // shockwave runs its course
            IsBurning = false;
            _perfectActive = false;
            CurrentMultiplier = 1f;
            EventBus.Publish(new NitroEvent { RacerIndex = RacerIndex, Active = false, IsShockwave = false });
        }

        public void AddNitro(float amount)
        {
            if (amount <= 0f || IsShockwave) return;
            Amount = Mathf.Min(Capacity, Amount + amount);
        }

        public void Tick(float dt, bool drifting, bool airborne, float speedMs)
        {
            if (_data == null) return;

            if (_perfectActive)
            {
                _perfectTimeLeft -= dt;
                if (_perfectTimeLeft <= 0f) _perfectActive = false;
            }

            if (IsShockwave)
            {
                _shockwaveLeft -= dt;
                CurrentMultiplier = _data.ShockwaveMultiplier;
                if (_shockwaveLeft <= 0f)
                {
                    IsShockwave = false;
                    IsBurning = false;
                    CurrentMultiplier = 1f;
                    EventBus.Publish(new NitroEvent { RacerIndex = RacerIndex, Active = false, IsShockwave = false });
                }
                return;
            }

            if (IsBurning)
            {
                Amount -= _burnRate * dt;
                CurrentMultiplier = _powerMult * (_perfectActive ? _data.PerfectNitroBonus : 1f);
                if (Amount <= 0f)
                {
                    Amount = 0f;
                    Release();
                }
            }
            else
            {
                CurrentMultiplier = 1f;
                // Passive + situational recharge.
                float gain = 1.2f; // trickle so the meter never feels dead
                if (drifting) gain += _data.NitroRechargeDrift;
                if (airborne && speedMs > 10f) gain += _data.NitroRechargeAir;
                AddNitro(gain * dt);
            }
        }

        public void OnNearMiss() { if (_data != null) AddNitro(_data.NitroRechargeNearMiss); }
        public void OnPickup(float amount) => AddNitro(amount);

#if UNITY_EDITOR
        public void EditorSetAmount(float v) => Amount = v;
#endif
    }
}
