using UnityEngine;
using Apex.Core;
using Apex.Customization;
using Apex.Vehicle;

namespace Apex.Garage
{
    /// <summary>
    /// Builds the garage at scene start: loads the vehicle database, feeds the
    /// roster to GarageManager, spawns the selected car on the showcase rig,
    /// applies its customization, runs the turntable.
    /// </summary>
    public class GarageBootstrap : MonoBehaviour
    {
        [SerializeField] private string _rigObject = "ShowcaseRig";
        [SerializeField] private float _turntableSpeed = 18f;

        private GameObject _showcase;
        private Transform _rig;

        private void Start()
        {
            var db = VehicleRoster.LoadOrBuildFallback();
            var garage = GarageManager.Instance ?? FindObjectOfType<GarageManager>();
            if (db == null || garage == null)
            {
                Debug.LogError("[APEX] GarageBootstrap: missing VehicleDatabase or GarageManager.");
                return;
            }
            garage.SetRoster(db.Vehicles);

            var rigGo = GameObject.Find(_rigObject);
            _rig = rigGo != null ? rigGo.transform : transform;
            RespawnShowcase();
            garage.SelectionChanged += OnSelectionChanged;
            // The UI may have started before the roster existed; refresh now.
            var ui = FindObjectOfType<UI.GarageUIController>();
            if (ui != null) ui.Refresh();
            // Garage keeps the menu groove playing (#18; synth fallback, never silent).
            if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.PlayMenuMusic();
        }

        private void OnDestroy()
        {
            var garage = GarageManager.Instance;
            if (garage != null) garage.SelectionChanged -= OnSelectionChanged;
        }

        private void Update()
        {
            if (_showcase != null)
                _showcase.transform.Rotate(Vector3.up, _turntableSpeed * Time.deltaTime, Space.Self);
        }

        private void OnSelectionChanged(OwnedVehicleData owned, VehicleData spec)
        {
            RespawnShowcase();
        }

        private void RespawnShowcase()
        {
            var garage = GarageManager.Instance ?? FindObjectOfType<GarageManager>();
            if (garage == null) return;
            var selected = garage.GetSelected();
            if (selected.Value == null) return;

            if (_showcase != null) Destroy(_showcase);
            _showcase = CarFactory.BuildCar(selected.Value, true);
            _showcase.transform.SetParent(_rig);
            _showcase.transform.localPosition = Vector3.zero;
            _showcase.transform.localRotation = Quaternion.Euler(0, -25f, 0);

            // Showcase: no physics driving, no audio.
            var car = _showcase.GetComponent<VehicleController>();
            if (car != null) { car.SetLocked(true); car.enabled = false; }
            var rb = _showcase.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.detectCollisions = false; }
            var audio = _showcase.GetComponent<VehicleAudioBridge>();
            if (audio != null) audio.enabled = false;

            CustomizationManager.Instance?.ApplyToCar(_showcase, selected.Key);
            GarageManager.ApplyUpgradesToCar(car, selected.Key);
        }
    }
}
