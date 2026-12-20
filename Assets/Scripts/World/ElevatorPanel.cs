using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Gameplay;
using LastLift.Player;

namespace LastLift.World
{
    /// <summary>
    /// Interactive lift control panel: floor buttons, door open/close, alarm and
    /// the emergency stop. Each button is its own IInteractable so the crosshair
    /// raycast can hit one at a time.
    /// </summary>
    public class ElevatorPanel : MonoBehaviour
    {
        readonly List<ElevatorButton> _buttons = new List<ElevatorButton>();

        public void Setup(ElevatorController lift, Transform parent)
        {
            float[] floors = { 72f, 64f, 52f, 47f, 39f, 33f, 19f, 0f };
            int[] floorIds = { 72, 64, 52, 47, 39, 33, 19, -4 };

            for (int i = 0; i < floorIds.Length; i++)
            {
                int idx = i;
                float col = idx % 2;
                float row = idx / 2;
                var btn = MakeButton(parent, "btn_" + floorIds[i],
                    new Vector3(0.075f + col * 0.085f, 1.42f - row * 0.085f, -0.008f),
                    floorIds[i] == -4 ? "B4" : floorIds[i].ToString(),
                    new Color(0.85f, 0.82f, 0.70f));
                btn.OnPressed = () => lift.RequestFloor(floorIds[idx]);
                _buttons.Add(btn);
            }

            var open = MakeButton(parent, "btn_open", new Vector3(0.075f, 1.05f, -0.008f), "◄►", new Color(0.72f, 0.78f, 0.74f));
            open.OnPressed = () => { lift.OpenDoors(); LastLift.UI.HUD.Instance?.Toast(Loc.Get("hud.doors_open")); };

            var close = MakeButton(parent, "btn_close", new Vector3(0.16f, 1.05f, -0.008f), "►◄", new Color(0.72f, 0.78f, 0.74f));
            close.OnPressed = () => { lift.CloseDoors(); LastLift.UI.HUD.Instance?.Toast(Loc.Get("hud.doors_close")); };

            var alarm = MakeButton(parent, "btn_alarm", new Vector3(0.075f, 0.93f, -0.008f), "!", new Color(0.86f, 0.30f, 0.22f));
            alarm.OnPressed = () => lift.SoundAlarm();

            var stop = MakeButton(parent, "btn_stop", new Vector3(0.16f, 0.93f, -0.008f), "STOP", new Color(0.90f, 0.25f, 0.18f));
            stop.OnPressed = () => lift.EmergencyStop();
        }

        ElevatorButton MakeButton(Transform parent, string name, Vector3 localPos, string label, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

            var body = MeshKit.Spawn("face", MeshKit.Box(new Vector3(0.055f, 0.055f, 0.012f)),
                MaterialKit.Button(name, color), go.transform, Vector3.zero, default, false);
            body.transform.localScale = Vector3.one;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.06f, 0.06f, 0.03f);
            col.center = new Vector3(0f, 0f, -0.008f);

            var btn = go.AddComponent<ElevatorButton>();
            btn.Label = label;
            return btn;
        }
    }

    public class ElevatorButton : MonoBehaviour, IInteractable
    {
        public string Label = "";
        public System.Action OnPressed;

        MeshRenderer _renderer;
        Color _baseColor = Color.white;
        float _flash;

        public string PromptKey => "prompt.button";
        public bool CanInteract => true;

        void Awake()
        {
            _renderer = GetComponentInChildren<MeshRenderer>();
            if (_renderer != null && _renderer.sharedMaterial != null)
                _baseColor = _renderer.sharedMaterial.GetColor("_BaseColor");
        }

        public void OnInteract(PlayerRig rig)
        {
            OnPressed?.Invoke();
            _flash = 1f;
            LastLift.Audio.AudioDirector.Instance?.PlayAt("button_beep", transform.position, 0.5f, Random.Range(0.98f, 1.04f));
        }

        void Update()
        {
            if (_flash <= 0f || _renderer == null) return;
            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 2.2f);
            if (_renderer.material.HasProperty("_BaseColor"))
                _renderer.material.SetColor("_BaseColor", Color.Lerp(_baseColor, Color.white, _flash));
        }
    }
}
