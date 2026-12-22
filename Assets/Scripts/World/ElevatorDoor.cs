using UnityEngine;
using LastLift.Audio;

namespace LastLift.World
{
    /// <summary>Two-leaf sliding door, 1.2 m clear opening, with motor and slam audio.</summary>
    public class ElevatorDoor : MonoBehaviour, LastLift.Gameplay.IInteractable
    {
        // --- IInteractable: aim at the doors and press E to open/close them.
        public string PromptKey => IsOpen ? "prompt.doors_close" : "prompt.doors_open";
        public bool CanInteract => true;

        public void OnInteract(LastLift.Player.PlayerRig rig)
        {
            bool open = IsOpen;
            if (open) Close(); else Open();
            LastLift.Audio.AudioDirector.Instance?.PlayAt(open ? "door_close" : "door_slide",
                transform.position, 0.7f);
            LastLift.UI.HUD.Instance?.Toast(
                LastLift.Core.Loc.Get(open ? "hud.doors_close" : "hud.doors_open"));
        }

        public float OpenWidth = 0.62f;
        public float Speed = 1.35f;

        public Transform LeftLeaf { get; private set; }
        public Transform RightLeaf { get; private set; }

        float _leftClosedX, _rightClosedX;
        float _openAmount;
        float _target;
        bool _blocked;
        AudioSource _motor;
        bool _wasMoving;
        bool _arriveSoundPlayed;

        public bool IsOpen => _openAmount > 0.92f;
        public bool IsClosed => _openAmount < 0.05f;
        public float OpenAmount => _openAmount;

        public void Setup(Transform left, Transform right)
        {
            LeftLeaf = left;
            RightLeaf = right;
            _leftClosedX = left.localPosition.x;
            _rightClosedX = right.localPosition.x;

            var go = new GameObject("door_motor");
            go.transform.SetParent(transform, false);
            _motor = go.AddComponent<AudioSource>();
            _motor.loop = true;
            _motor.playOnAwake = false;
            _motor.spatialBlend = 1f;
            _motor.minDistance = 1.2f;
            _motor.maxDistance = 14f;
            _motor.clip = AudioDirector.Instance != null ? AudioDirector.Instance.Clip("door_slide") : null;
            _motor.volume = 0f;
        }

        public void Open() { if (!_blocked) _target = 1f; }
        public void Close() { _target = 0f; }

        public void SetBlocked(bool blocked) { _blocked = blocked; }

        public void SnapOpen(bool open)
        {
            _target = open ? 1f : 0f;
            _openAmount = _target;
            Apply();
        }

        void Update()
        {
            if (LeftLeaf == null) return;
            if (Mathf.Abs(_openAmount - _target) < 0.001f)
            {
                if (_wasMoving) { _wasMoving = false; if (_motor != null) _motor.volume = 0f; }
                return;
            }

            _wasMoving = true;
            _arriveSoundPlayed = false;
            _openAmount = Mathf.MoveTowards(_openAmount, _target, Speed * Time.deltaTime);
            Apply();

            if (_motor != null)
            {
                _motor.volume = Mathf.Lerp(_motor.volume, 0.45f, Time.deltaTime * 6f);
                if (!_motor.isPlaying && _motor.clip != null) _motor.Play();
            }

            if (Mathf.Abs(_openAmount - _target) < 0.02f && !_arriveSoundPlayed)
            {
                _arriveSoundPlayed = true;
                if (_motor != null) _motor.volume = 0f;
                if (_target > 0.5f)
                    AudioDirector.Instance?.PlayAt("door_stop", transform.position, 0.5f, Random.Range(0.95f, 1.05f));
                else
                    AudioDirector.Instance?.PlayAt("door_close", transform.position, 0.75f, Random.Range(0.96f, 1.04f));
            }
        }

        void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, _openAmount);
            if (LeftLeaf != null)
                LeftLeaf.localPosition = new Vector3(_leftClosedX - eased * OpenWidth, LeftLeaf.localPosition.y, LeftLeaf.localPosition.z);
            if (RightLeaf != null)
                RightLeaf.localPosition = new Vector3(_rightClosedX + eased * OpenWidth, RightLeaf.localPosition.y, RightLeaf.localPosition.z);
        }
    }
}
