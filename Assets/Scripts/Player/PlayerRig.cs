using UnityEngine;
using LastLift.Core;
using LastLift.CameraModes;

namespace LastLift.Player
{
    /// <summary>
    /// Assembles the player hierarchy in code: CharacterController -> yaw pivot ->
    /// pitch pivot -> camera, plus flashlight, interactor and camera shake.
    /// </summary>
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        public FirstPersonController Mover { get; private set; }
        public PlayerInput Input { get; private set; }
        public CameraModeController CamMode { get; private set; }
        public FlashlightController Flashlight { get; private set; }
        public Interactor Interaction { get; private set; }
        public CameraShake Shake { get; private set; }
        public Camera Cam { get; private set; }

        Transform _yaw;
        Transform _pitch;

        public static PlayerRig Create(Vector3 spawn)
        {
            if (Instance != null) return Instance;

            var go = new GameObject("Player");
            go.transform.position = spawn;
            go.tag = "Player";

            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.30f;
            cc.height = 1.78f;
            cc.center = new Vector3(0f, 0.89f, 0f);

            var input = go.AddComponent<PlayerInput>();
            var mover = go.AddComponent<FirstPersonController>();
            var rig = go.AddComponent<PlayerRig>();

            var yaw = new GameObject("Yaw").transform;
            yaw.SetParent(go.transform, false);
            yaw.localPosition = new Vector3(0f, 1.66f, 0f);

            var pitch = new GameObject("Pitch").transform;
            pitch.SetParent(yaw, false);

            var camGo = new GameObject("MainCamera");
            camGo.transform.SetParent(pitch, false);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.035f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = GameSettings.Fov;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            // Deterministic clear: no skybox in this project, so pin a near-black
            // background instead of relying on pipeline defaults.
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.016f, 0.020f, 0.028f, 1f);
            camGo.AddComponent<AudioListener>();

            var shake = camGo.AddComponent<CameraShake>();
            shake.Init(pitch);

            var camMode = go.AddComponent<CameraModeController>();
            camMode.Init(cam, yaw, pitch, input);

            var flashlight = go.AddComponent<FlashlightController>();
            flashlight.Init(input);

            var interactor = go.AddComponent<Interactor>();
            interactor.Init(cam, input);

            mover.Init(yaw, input);

            rig.Mover = mover;
            rig.Input = input;
            rig.CamMode = camMode;
            rig.Flashlight = flashlight;
            rig.Interaction = interactor;
            rig.Shake = shake;
            rig.Cam = cam;
            rig._yaw = yaw;
            rig._pitch = pitch;
            Instance = rig;
            return rig;
        }

        public Vector3 EyePosition => Cam != null ? Cam.transform.position : transform.position + Vector3.up * 1.66f;

        public void Teleport(Vector3 pos, float yaw, float pitch)
        {
            Mover.Teleport(pos);
            CamMode.SetLook(yaw, pitch);
        }

        public void SetActive(bool active)
        {
            Input.InputLocked = !active;
            Mover.enabled = active;
        }
    }
}
