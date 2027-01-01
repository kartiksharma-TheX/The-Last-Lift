using UnityEngine;
using Apex.Mobile;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.Gameplay
{
    /// <summary>
    /// Binds MobileInputManager to the player's car each physics step and
    /// runs player-side systems: near-miss detection, top-speed records.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public class PlayerDriver : MonoBehaviour
    {
        [SerializeField] private float _nearMissDistance = 3.2f;
        [SerializeField] private float _nearMissMinSpeed = 25f;
        [SerializeField] private float _nearMissCooldown = 1.5f;

        private VehicleController _car;
        private float _nearMissTimer;

        private void Awake()
        {
            _car = GetComponent<VehicleController>();
        }

        private void Start()
        {
            if (MobileInputManager.Instance != null)
                MobileInputManager.Instance.BindPlayer(_car);
        }

        private void FixedUpdate()
        {
            if (_car == null || _car.ControlsLocked) return;
            var input = MobileInputManager.Instance != null
                ? MobileInputManager.Instance.BuildInput()
                : new VehicleController.InputState();
            _car.Input = input;
            _nearMissTimer -= Time.fixedDeltaTime;
            if (_nearMissTimer <= 0f) CheckNearMiss();
        }

        private void Update()
        {
            if (_car != null && Progression.ProgressionManager.Instance != null)
                Progression.ProgressionManager.Instance.RecordTopSpeed(_car.SpeedKmh);
        }

        private void CheckNearMiss()
        {
            var mgr = RaceManager.Instance;
            if (mgr == null || _car.SpeedMs < _nearMissMinSpeed) return;
            foreach (var other in mgr.Racers)
            {
                if (other == null || other == _car) continue;
                Vector3 rel = other.transform.position - transform.position;
                float ahead = Vector3.Dot(rel, transform.forward);
                if (ahead < -2f || ahead > 12f) continue;
                float side = Mathf.Abs(Vector3.Dot(rel, transform.right));
                float closing = Vector3.Dot(_car.Rb.velocity - other.Rb.velocity, transform.forward);
                if (side < _nearMissDistance && closing > 3f)
                {
                    _car.Nitro?.OnNearMiss();
                    _nearMissTimer = _nearMissCooldown;
                    return;
                }
            }
        }
    }
}
