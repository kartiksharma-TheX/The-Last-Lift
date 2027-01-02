using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Garage;
using Apex.Progression;

namespace Apex.UI
{
    /// <summary>
    /// Functional garage UI: browse roster, buy/select cars, buy the 7
    /// upgrades, pick paints. All purchases spend real credits from the save.
    /// </summary>
    public class GarageUIController : MonoBehaviour
    {
        private Text _nameText;
        private Text _statsText;
        private Text _creditsText;
        private Button _prevButton;
        private Button _nextButton;
        private Button _actionButton;
        private Button _playButton;
        private Button _backButton;
        private Transform _upgradeParent;
        private Transform _paintParent;

        private int _index;
        private static readonly string[] UpgradeCats =
            { "engine", "turbo", "transmission", "tyres", "suspension", "brakes", "nitro" };

        public void Wire(Text nameText, Text statsText, Text creditsText,
            Button prev, Button next, Button action, Button play, Button back,
            Transform upgradeParent, Transform paintParent)
        {
            _nameText = nameText;
            _statsText = statsText;
            _creditsText = creditsText;
            _prevButton = prev;
            _nextButton = next;
            _actionButton = action;
            _playButton = play;
            _backButton = back;
            _upgradeParent = upgradeParent;
            _paintParent = paintParent;
        }

        private void Start()
        {
            if (_prevButton != null) _prevButton.onClick.AddListener(() => Step(-1));
            if (_nextButton != null) _nextButton.onClick.AddListener(() => Step(1));
            if (_backButton != null) _backButton.onClick.AddListener(() => GameManager.Instance?.QuitToMenu());
            if (_playButton != null) _playButton.onClick.AddListener(() =>
            {
                var cfg = Resources.Load<Racing.RaceConfig>(Gameplay.RaceSelection.ConfigPath);
                string scene = cfg != null ? cfg.TrackScene : "Race_TokyoNeon";
                GameManager.Instance?.GoToRace(scene);
            });
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.CreditsChanged += OnCredits;
            Refresh();
        }

        private void OnDestroy()
        {
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.CreditsChanged -= OnCredits;
        }

        private void OnCredits(int credits, int delta) => Refresh();

        private void Step(int dir)
        {
            var garage = GarageManager.Instance;
            if (garage == null || garage.Roster.Count == 0) return;
            _index = (_index + dir + garage.Roster.Count) % garage.Roster.Count;
            Refresh();
        }

        public void Refresh()
        {
            var garage = GarageManager.Instance;
            if (garage == null || garage.Roster.Count == 0) return;
            _index = Mathf.Clamp(_index, 0, garage.Roster.Count - 1);
            var spec = garage.Roster[_index];
            var owned = garage.FindOwned(spec.VehicleId);
            bool isSelected = SaveSystem.Data.Garage.SelectedVehicleId == spec.VehicleId;

            if (_nameText != null)
                _nameText.text = $"{spec.DisplayName}\n{spec.Class}  •  {spec.TopSpeedKmh:0} km/h  •  {spec.ZeroToHundredSec:0.0}s";
            if (_creditsText != null)
                _creditsText.text = $"{SaveSystem.Data.Profile.Credits:N0} CR  •  Lv {SaveSystem.Data.Profile.Level}";
            if (_statsText != null)
            {
                var bars = GarageManager.StatBars(spec, owned);
                _statsText.text = $"SPD {bars[0]:0%}  ACC {bars[1]:0%}  GRIP {bars[2]:0%}  NITRO {bars[3]:0%}  BRK {bars[4]:0%}";
            }

            // Action button: Select / Selected / Buy.
            if (_actionButton != null)
            {
                _actionButton.onClick.RemoveAllListeners();
                var label = _actionButton.GetComponentInChildren<Text>();
                if (owned == null)
                {
                    bool locked = SaveSystem.Data.Profile.Level < spec.UnlockLevel;
                    if (label != null) label.text = locked ? $"LOCKED — LV {spec.UnlockLevel}" : $"BUY — {spec.PriceCredits:N0} CR";
                    if (!locked) _actionButton.onClick.AddListener(() =>
                    {
                        if (garage.Purchase(spec.VehicleId)) garage.Select(spec.VehicleId);
                        Refresh();
                    });
                }
                else if (!isSelected)
                {
                    if (label != null) label.text = "SELECT";
                    _actionButton.onClick.AddListener(() => { garage.Select(spec.VehicleId); Refresh(); });
                }
                else if (label != null) label.text = "SELECTED";
            }

            RebuildUpgrades(garage, spec, owned);
            RebuildPaints(spec, owned);
        }

        private void RebuildUpgrades(GarageManager garage, Vehicle.VehicleData spec, OwnedVehicleData owned)
        {
            if (_upgradeParent == null) return;
            foreach (Transform child in _upgradeParent) Destroy(child.gameObject);
            foreach (var cat in UpgradeCats)
            {
                int lvl = owned != null ? garage.GetUpgradeLevel(owned, cat) : 0;
                string label = owned == null
                    ? $"{cat.ToUpper()}: —"
                    : lvl >= 5 ? $"{cat.ToUpper()}: MAX" : $"{cat.ToUpper()}: Lv{lvl} → {RewardsCalculator.UpgradeCost(cat, lvl + 1):N0}";
                var btn = UiFactory.MkButton(_upgradeParent, $"Up_{cat}", label, null, 30);
                UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 92f);
                if (owned != null && lvl < 5)
                    btn.onClick.AddListener(() =>
                    {
                        if (garage.BuyUpgrade(spec.VehicleId, cat)) Audio.AudioManager.Instance?.UiConfirm();
                        else Audio.AudioManager.Instance?.UiError();
                        Refresh();
                    });
            }
        }

        private void RebuildPaints(Vehicle.VehicleData spec, OwnedVehicleData owned)
        {
            if (_paintParent == null) return;
            foreach (Transform child in _paintParent) Destroy(child.gameObject);
            var custom = Customization.CustomizationManager.Instance;
            if (custom == null || owned == null) return;
            foreach (var paint in new[] { "stock_black", "crimson", "arctic", "azure", "gold", "matte_graphite" })
            {
                string id = paint;
                bool active = owned.PaintId == id;
                var btn = UiFactory.MkButton(_paintParent, $"Paint_{id}", $"{(active ? "[X] " : "")}{id}", null, 28);
                UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 84f);
                btn.onClick.AddListener(() =>
                {
                    if (custom.SetPaint(owned, id)) Refresh();
                });
            }
        }
    }
}
