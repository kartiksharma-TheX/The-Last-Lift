using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Player;
using LastLift.World;

namespace LastLift.Gameplay
{
    public class PassengerProfile
    {
        public string Id;
        public string NameKey;
        public string Apartment;
        public bool IsHuman;
        public float WeightKg;
        public int Heartbeats;
        public int ThermalSignals;
        public int VisiblePersons;
        public string IdCardMatch;      // "MATCH", "MISMATCH", "NO CARD"
        public string PhotoMatch;
        public string Inconsistency;
        public string DialogueKey;
    }

    /// <summary>
    /// The signature mechanic: decide whether the person at the door is a real
    /// resident. Ten signals, one decision, permanent consequences.
    /// </summary>
    public class PassengerVerification : MonoBehaviour
    {
        public static PassengerVerification Instance { get; private set; }

        public PassengerProfile Current { get; private set; }
        public bool EncounterActive { get; private set; }

        readonly List<PassengerProfile> _queue = new List<PassengerProfile>();
        GameObject _figure;

        public static PassengerVerification Create(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("PassengerVerification");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PassengerVerification>();
            v.BuildQueue();
            Instance = v;
            return v;
        }

        void BuildQueue()
        {
            _queue.Add(new PassengerProfile
            {
                Id = "evelyn_brooks", NameKey = "pax.evelyn", Apartment = "5204", IsHuman = false,
                WeightKg = 58f, Heartbeats = 0, ThermalSignals = 1, VisiblePersons = 1,
                IdCardMatch = "MATCH", PhotoMatch = "MATCH", Inconsistency = "No pulse. Died 2023.",
                DialogueKey = "sub.evelyn_1"
            });
            _queue.Add(new PassengerProfile
            {
                Id = "maya_singh", NameKey = "pax.maya", Apartment = "3907", IsHuman = true,
                WeightKg = 64f, Heartbeats = 1, ThermalSignals = 1, VisiblePersons = 1,
                IdCardMatch = "MATCH", PhotoMatch = "MISMATCH", Inconsistency = "Photo is 6 years old.",
                DialogueKey = "sub.maya_1"
            });
            _queue.Add(new PassengerProfile
            {
                Id = "fake_thomas", NameKey = "pax.thomas", Apartment = "1902", IsHuman = false,
                WeightKg = 138f, Heartbeats = 2, ThermalSignals = 1, VisiblePersons = 1,
                IdCardMatch = "MATCH", PhotoMatch = "MATCH", Inconsistency = "138 kg. Two heartbeats.",
                DialogueKey = "sub.fake_survivor"
            });
            _queue.Add(new PassengerProfile
            {
                Id = "daniel_mercer", NameKey = "pax.daniel", Apartment = "3301", IsHuman = true,
                WeightKg = 82f, Heartbeats = 1, ThermalSignals = 1, VisiblePersons = 1,
                IdCardMatch = "MISMATCH", PhotoMatch = "MATCH", Inconsistency = "Badge expired 2026.",
                DialogueKey = "sub.daniel_1"
            });
        }

        public void StartNextEncounter()
        {
            if (EncounterActive || _queue.Count == 0) return;
            Current = _queue[0];
            _queue.RemoveAt(0);
            EncounterActive = true;

            var lift = ElevatorController.Instance;
            if (lift != null)
            {
                lift.VisiblePersons = Current.VisiblePersons;
                lift.ThermalSignals = Current.ThermalSignals;
                lift.Heartbeats = Current.Heartbeats;
                lift.SetPhantomWeight(Current.WeightKg - 78f);
                lift.IdentityStatus = Current.IdCardMatch == "MATCH" ? "VERIFIED" : "UNKNOWN";
            }

            SpawnFigure();
            LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle(Current.DialogueKey));
            LastLift.UI.HUD.Instance?.Toast("PASSENGER AT DOOR — VERIFY BEFORE ACCEPTING");
        }

        void SpawnFigure()
        {
            if (_figure != null) Destroy(_figure);
            var lift = ElevatorController.Instance;
            if (lift == null) return;

            _figure = new GameObject("PassengerFigure");
            _figure.transform.SetParent(transform, false);
            _figure.transform.position = lift.transform.position + new Vector3(0f, 0f, 1.9f);

            var skin = MaterialKit.Flat("paxSkin", new Color(0.66f, 0.58f, 0.52f), 0.38f);
            var cloth = MaterialKit.Flat("paxCloth", new Color(0.22f, 0.24f, 0.27f), 0.20f);

            MeshKit.Spawn("torso", MeshKit.Cylinder(0.19f, 0.72f, 12), cloth, _figure.transform, new Vector3(0f, 1.20f, 0f), default, false);
            MeshKit.Spawn("head", MeshKit.Cylinder(0.105f, 0.24f, 12), skin, _figure.transform, new Vector3(0f, 1.74f, 0f), default, false);
            MeshKit.Spawn("leg_l", MeshKit.Cylinder(0.07f, 0.82f, 8), cloth, _figure.transform, new Vector3(-0.10f, 0.42f, 0f), default, false);
            MeshKit.Spawn("leg_r", MeshKit.Cylinder(0.07f, 0.82f, 8), cloth, _figure.transform, new Vector3(0.10f, 0.42f, 0f), default, false);

            var trigger = _figure.AddComponent<BoxCollider>();
            trigger.size = new Vector3(0.6f, 1.85f, 0.6f);
            trigger.center = new Vector3(0f, 0.95f, 0f);
            trigger.isTrigger = true;

            var interactable = _figure.AddComponent<PassengerInteractable>();
            interactable.Owner = this;
        }

        public void Accept()
        {
            if (!EncounterActive) return;
            GameManager.Instance.Data.acceptedPassengers.Add(Current.Id);
            bool correct = Current.IsHuman;
            LastLift.UI.HUD.Instance?.Toast(correct
                ? Loc.Get("pax.accept_ok")
                : Loc.Get("pax.accept_bad"));
            if (!correct)
            {
                GameManager.Instance.SetFlag("accepted_imitation");
                LastLift.Horror.HorrorDirector.Instance?.AddFear(25f);
                LastLift.AI.OccupantAI.Instance?.Activate(_figure != null ? _figure.transform.position : Vector3.forward * 2f);
            }
            else
            {
                GameManager.Instance.SetFlag("saved_" + Current.Id);
            }
            Finish();
        }

        public void Reject()
        {
            if (!EncounterActive) return;
            GameManager.Instance.Data.rejectedPassengers.Add(Current.Id);
            bool correct = !Current.IsHuman;
            LastLift.UI.HUD.Instance?.Toast(correct
                ? Loc.Get("pax.reject_ok")
                : Loc.Get("pax.reject_bad"));
            if (!correct)
            {
                GameManager.Instance.SetFlag("abandoned_human");
                LastLift.Horror.HorrorDirector.Instance?.AddFear(15f);
            }
            else
            {
                GameManager.Instance.SetFlag("rejected_" + Current.Id);
            }
            Finish();
        }

        void Finish()
        {
            EncounterActive = false;
            if (_figure != null) Destroy(_figure);
            LastLift.UI.HUD.Instance?.SetSubtitle("");
            var lift = ElevatorController.Instance;
            if (lift != null)
            {
                lift.SetPhantomWeight(0f);
                lift.VisiblePersons = 0;
                lift.ThermalSignals = 0;
                lift.Heartbeats = 0;
                lift.IdentityStatus = "UNKNOWN";
            }
            Current = null;
        }
    }

    /// <summary>Interaction shim: talking to the passenger opens the decision.</summary>
    public class PassengerInteractable : MonoBehaviour, IInteractable
    {
        public PassengerVerification Owner;

        public string PromptKey => "prompt.verify";
        public bool CanInteract => Owner != null && Owner.EncounterActive;

        public void OnInteract(PlayerRig rig)
        {
            var p = Owner.Current;
            if (p == null) return;
            LastLift.UI.HUD.Instance?.Toast(string.Format(
                "{0}  |  {1}\nW {2}KG  HB {3}  TH {4}  ID {5}\n{6}",
                Loc.Get(p.NameKey), p.Apartment, Mathf.RoundToInt(p.WeightKg),
                p.Heartbeats, p.ThermalSignals, p.IdCardMatch, p.Inconsistency), 8f);
            LastLift.UI.HUD.Instance?.SetPrompt("[ACCEPT] / [REJECT] — open pause menu to decide");
            LastLift.Audio.AudioDirector.Instance?.Play2D("ui_click", 0.6f);
        }
    }
}
