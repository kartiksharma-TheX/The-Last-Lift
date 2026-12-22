using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using LastLift.Core;
using LastLift.Audio;
using LastLift.UI;

namespace LastLift.World
{
    /// <summary>
    /// THE LAST LIFT — elevator E-07.
    /// Cabin: 2.40 m wide x 2.60 m deep x 2.50 m high, 1.20 m door opening.
    /// Everything is generated procedurally: shell, doors, panel, indicator,
    /// mirror, lights, sensors. Persistent across the whole campaign — floors
    /// load around it, the cabin never unloads.
    /// </summary>
    public class ElevatorController : MonoBehaviour
    {
        public const float Width = 2.40f;
        public const float Depth = 2.60f;
        public const float Height = 2.50f;
        public const float DoorClear = 1.20f;

        public static ElevatorController Instance { get; private set; }

        public ElevatorDoor Doors { get; private set; }
        public FloorIndicator Indicator { get; private set; }
        public MirrorSurface Mirror { get; private set; }
        public ElevatorPanel Panel { get; private set; }
        public Transform CabinRoot { get; private set; }

        public int CurrentFloor { get; private set; } = 47;
        public int TargetFloor { get; private set; } = 47;
        public bool IsMoving { get; private set; }

        // --- sensor state, read by the verification screen and the AI ---
        public float WeightKg { get; private set; }
        public int VisiblePersons { get; set; }
        public int ThermalSignals { get; set; }
        public int Heartbeats { get; set; }
        public string IdentityStatus { get; set; } = "UNKNOWN";

        Light _mainLight;
        Light _emergencyLight;
        MeshRenderer _mainLampRenderer;
        AudioSource _motorLoop;
        Canvas _sensorCanvas;
        Text _sensorText;
        Coroutine _moveRoutine;
        float _baseWeight;
        bool _alarmActive;
        bool _doorsLocked;

        public static ElevatorController Build(Transform parent, Vector3 origin)
        {
            var go = new GameObject("Elevator_E07");
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            var lift = go.AddComponent<ElevatorController>();
            lift.Construct();
            Instance = lift;
            return lift;
        }

        void Construct()
        {
            CabinRoot = transform;
            BuildShell();
            BuildDoors();
            BuildLighting();
            BuildFixtures();
            BuildPanel();
            BuildIndicator();
            BuildSensorScreen();
            BuildAudio();

            WeightKg = 0f;
            _baseWeight = 0f;
            VisiblePersons = 0;
            ThermalSignals = 0;
            Heartbeats = 0;
        }

        // ------------------------------------------------------------ geometry
        void BuildShell()
        {
            var steel = MaterialKit.Steel();
            var darkSteel = MaterialKit.SteelDark();
            var rubber = MaterialKit.Rubber();
            var ceilingMat = MaterialKit.Ceiling();

            // floor
            var floor = MeshKit.Spawn("floor", MeshKit.Plane(Width, Depth, new Vector2(2f, 2f)),
                rubber, transform, new Vector3(0f, 0.005f, 0f), default, false);
            MeshKit.AddBoxCollider(floor, new Vector3(Width, 0.06f, Depth));
            floor.transform.localPosition = new Vector3(0f, -0.03f, 0f);

            // ceiling
            var ceil = MeshKit.Spawn("ceiling", MeshKit.Plane(Width, Depth, new Vector2(2f, 2f)),
                ceilingMat, transform, new Vector3(0f, Height, 0f), new Vector3(180f, 0f, 0f), false);
            MeshKit.AddBoxCollider(ceil, new Vector3(Width, 0.06f, Depth));
            ceil.transform.localPosition = new Vector3(0f, Height + 0.03f, 0f);

            // back wall (-Z)
            Wall("wall_back", new Vector3(Width, Height, 0.08f), new Vector3(0f, Height * 0.5f, -Depth * 0.5f - 0.04f), steel);

            // side walls
            Wall("wall_left", new Vector3(0.08f, Height, Depth), new Vector3(-Width * 0.5f - 0.04f, Height * 0.5f, 0f), darkSteel);
            Wall("wall_right", new Vector3(0.08f, Height, Depth), new Vector3(Width * 0.5f + 0.04f, Height * 0.5f, 0f), darkSteel);

            // front wall with a 1.2 m door gap: two piers + header
            float pierW = (Width - DoorClear) * 0.5f;
            Wall("wall_front_l", new Vector3(pierW, Height, 0.08f),
                 new Vector3(-(DoorClear * 0.5f + pierW * 0.5f), Height * 0.5f, Depth * 0.5f + 0.04f), steel);
            Wall("wall_front_r", new Vector3(pierW, Height, 0.08f),
                 new Vector3(DoorClear * 0.5f + pierW * 0.5f, Height * 0.5f, Depth * 0.5f + 0.04f), steel);
            Wall("wall_front_h", new Vector3(DoorClear, Height - 2.12f, 0.08f),
                 new Vector3(0f, 2.12f + (Height - 2.12f) * 0.5f, Depth * 0.5f + 0.04f), steel);
        }

        void Wall(string name, Vector3 size, Vector3 pos, Material mat)
        {
            var go = MeshKit.Spawn(name, MeshKit.Box(size, new Vector2(2f, 2f)), mat, transform, pos, default, false);
            MeshKit.AddBoxCollider(go, size);
        }

        void BuildDoors()
        {
            var doorMat = MaterialKit.Steel();
            float leafW = DoorClear * 0.5f + 0.03f;
            float leafH = 2.10f;
            float z = Depth * 0.5f - 0.03f;

            var left = MeshKit.Spawn("door_leaf_L", MeshKit.Box(new Vector3(leafW, leafH, 0.05f)),
                doorMat, transform, new Vector3(-leafW * 0.5f, leafH * 0.5f + 0.02f, z), default, false);
            MeshKit.AddBoxCollider(left, new Vector3(leafW, leafH, 0.05f));

            var right = MeshKit.Spawn("door_leaf_R", MeshKit.Box(new Vector3(leafW, leafH, 0.05f)),
                doorMat, transform, new Vector3(leafW * 0.5f, leafH * 0.5f + 0.02f, z), default, false);
            MeshKit.AddBoxCollider(right, new Vector3(leafW, leafH, 0.05f));

            var doorRoot = new GameObject("Doors");
            doorRoot.transform.SetParent(transform, false);

            Doors = doorRoot.AddComponent<ElevatorDoor>();
            Doors.Setup(left.transform, right.transform);
            Doors.SnapOpen(false);
        }

        void BuildLighting()
        {
            // main fluorescent panel
            var lampPos = new Vector3(0f, Height - 0.06f, 0f);
            var lamp = MeshKit.Spawn("lamp_panel", MeshKit.Plane(1.05f, 0.55f, new Vector2(1f, 1f)),
                MaterialKit.Emissive("liftLamp", new Color(0.92f, 0.95f, 1.0f)), transform,
                lampPos, new Vector3(180f, 0f, 0f), false);
            _mainLampRenderer = lamp.GetComponent<MeshRenderer>();

            var lgo = new GameObject("Light_Main");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, Height - 0.18f, 0f);
            _mainLight = lgo.AddComponent<Light>();
            _mainLight.type = LightType.Point;
            _mainLight.range = 5.2f;
            _mainLight.intensity = 1.55f;
            _mainLight.color = new Color(0.93f, 0.96f, 1.0f);
            _mainLight.shadows = LightShadows.Soft;
            _mainLight.shadowStrength = 0.62f;

            // emergency red
            var ego = new GameObject("Light_Emergency");
            ego.transform.SetParent(transform, false);
            ego.transform.localPosition = new Vector3(0f, Height - 0.30f, -Depth * 0.5f + 0.12f);
            _emergencyLight = ego.AddComponent<Light>();
            _emergencyLight.type = LightType.Point;
            _emergencyLight.range = 3.4f;
            _emergencyLight.intensity = 0f;
            _emergencyLight.color = new Color(0.95f, 0.14f, 0.10f);
            _emergencyLight.shadows = LightShadows.None;

            var emLamp = MeshKit.Spawn("lamp_emergency", MeshKit.Box(new Vector3(0.16f, 0.05f, 0.05f)),
                MaterialKit.Emissive("emergencyLamp", new Color(0.85f, 0.10f, 0.08f)), transform,
                new Vector3(0f, Height - 0.30f, -Depth * 0.5f + 0.09f), default, false);
            emLamp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildFixtures()
        {
            // mirror on the back wall
            var plate = MeshKit.Spawn("mirror_plate", MeshKit.Panel(1.55f, 1.85f, new Vector2(1f, 1f)),
                MaterialKit.MirrorPlate(), transform, new Vector3(0f, 1.42f, -Depth * 0.5f + 0.02f), default, false);
            var frame = MeshKit.Spawn("mirror_frame", MeshKit.Box(new Vector3(1.63f, 1.93f, 0.03f)),
                MaterialKit.SteelDark(), transform, new Vector3(0f, 1.42f, -Depth * 0.5f + 0.005f), default, false);
            frame.transform.SetSiblingIndex(plate.transform.GetSiblingIndex());

            Mirror = gameObject.AddComponent<MirrorSurface>();
            var mainCam = LastLift.Player.PlayerRig.Instance != null ? LastLift.Player.PlayerRig.Instance.Cam : Camera.main;
            Mirror.Setup(plate.transform, mainCam, Vector3.back);

            // handrail along the back wall
            var rail = MeshKit.Spawn("handrail", MeshKit.Cylinder(0.028f, 1.9f, 12),
                MaterialKit.Steel(), transform, new Vector3(0f, 1.02f, -Depth * 0.5f + 0.10f), new Vector3(0f, 0f, 90f));
            rail.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // ventilation hatch
            MeshKit.Spawn("vent_hatch", MeshKit.Box(new Vector3(0.62f, 0.42f, 0.03f)),
                MaterialKit.SteelDark(), transform, new Vector3(0f, Height - 0.28f, -Depth * 0.5f + 0.02f), default, false);

            // security camera dome in the corner
            var camBody = MeshKit.Spawn("security_cam", MeshKit.Cylinder(0.055f, 0.09f, 12),
                MaterialKit.Plastic("camBody", new Color(0.10f, 0.10f, 0.11f)), transform,
                new Vector3(Width * 0.5f - 0.18f, Height - 0.16f, -Depth * 0.5f + 0.18f), new Vector3(68f, 0f, 0f), false);
            camBody.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // telephone box
            MeshKit.Spawn("telephone", MeshKit.Box(new Vector3(0.20f, 0.28f, 0.06f)),
                MaterialKit.Plastic("phone", new Color(0.12f, 0.13f, 0.14f)), transform,
                new Vector3(-Width * 0.5f + 0.14f, 1.30f, -Depth * 0.5f + 0.10f), default, false);
        }

        void BuildPanel()
        {
            var panelRoot = new GameObject("ControlPanel");
            panelRoot.transform.SetParent(transform, false);
            panelRoot.transform.localPosition = new Vector3(Width * 0.5f - 0.02f, 0f, 0.55f);
            panelRoot.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            MeshKit.Spawn("panel_body", MeshKit.Box(new Vector3(0.30f, 0.80f, 0.02f)),
                MaterialKit.SteelDark(), panelRoot.transform, new Vector3(0.11f, 1.22f, 0.0f), default, false);

            Panel = panelRoot.AddComponent<ElevatorPanel>();
            Panel.Setup(this, panelRoot.transform);
        }

        void BuildIndicator()
        {
            var go = new GameObject("IndicatorRoot");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.30f, Depth * 0.5f - 0.02f);
            Indicator = go.AddComponent<FloorIndicator>();
            Indicator.Setup(go.transform, Vector3.zero);
            Indicator.SetFloor(CurrentFloor);
        }

        void BuildSensorScreen()
        {
            var go = new GameObject("SensorScreen");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(-Width * 0.5f + 0.02f, 1.55f, 0.35f);
            // -90° yaw: screen front (+X) faces the cabin interior where the
            // player stands; +90° pointed it into the wall (mirrored backside).
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            go.transform.localScale = Vector3.one * 0.0012f;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 260f);

            var bg = new GameObject("bg");
            bg.transform.SetParent(go.transform, false);
            var img = bg.AddComponent<Image>();
            img.color = new Color(0.015f, 0.03f, 0.025f, 0.94f);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 260f);

            var textGo = new GameObject("lines");
            textGo.transform.SetParent(go.transform, false);
            _sensorText = textGo.AddComponent<Text>();
            _sensorText.font = FontKit.Get();
            _sensorText.fontSize = 24;
            _sensorText.alignment = TextAnchor.UpperLeft;
            _sensorText.color = new Color(0.42f, 0.92f, 0.62f);
            _sensorText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _sensorText.text = "";
            var tRt = textGo.GetComponent<RectTransform>();
            tRt.sizeDelta = new Vector2(280f, 240f);
            _sensorCanvas = canvas;
        }

        void BuildAudio()
        {
            var go = new GameObject("lift_motor");
            go.transform.SetParent(transform, false);
            _motorLoop = go.AddComponent<AudioSource>();
            _motorLoop.loop = true;
            _motorLoop.playOnAwake = false;
            _motorLoop.spatialBlend = 0.85f;
            _motorLoop.minDistance = 2f;
            _motorLoop.maxDistance = 30f;
            _motorLoop.volume = 0f;
        }

        // -------------------------------------------------------------- runtime
        void Update()
        {
            // weight drifts toward the target so the sensor readout animates
            float target = _baseWeight + (LastLift.Player.PlayerRig.Instance != null ? 78f : 0f);
            WeightKg = Mathf.Lerp(WeightKg, target, Time.deltaTime * 2.5f);
            UpdateSensorScreen();

            if (_alarmActive && _emergencyLight != null)
            {
                _emergencyLight.intensity = Mathf.Lerp(0.2f, 2.6f, Mathf.PingPong(Time.time * 1.6f, 1f));
            }
        }

        void UpdateSensorScreen()
        {
            if (_sensorText == null) return;
            _sensorText.text = string.Format(
                "VISIBLE PERSONS: {0:00}\nTHERMAL SIGNALS: {1:00}\nHEARTBEATS: {2:00}\nWEIGHT: {3:000} KG\nIDENTITY: {4}",
                VisiblePersons, ThermalSignals, Heartbeats, Mathf.RoundToInt(WeightKg), IdentityStatus);
        }

        public void SetPhantomWeight(float kg) { _baseWeight = kg; }

        public void SetDoorsLocked(bool locked)
        {
            _doorsLocked = locked;
            Doors.SetBlocked(locked);
        }

        public void RequestFloor(int floor)
        {
            if (IsMoving || floor == CurrentFloor)
            {
                if (floor == CurrentFloor) { OpenDoors(); }
                return;
            }
            if (_doorsLocked)
            {
                HUD.Instance?.Toast(Loc.Get("hud.doors_locked"));
                return;
            }
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(MoveTo(floor));
        }

        IEnumerator MoveTo(int floor)
        {
            TargetFloor = floor;
            Indicator.SetTarget(floor);
            CloseDoors();
            yield return new WaitForSeconds(0.55f);

            IsMoving = true;
            HUD.Instance?.Toast(Loc.Get("hud.moving") + " " + (floor < 0 ? "B" + (-floor) : floor.ToString()));
            AudioDirector.Instance?.PlayAt("lift_start", transform.position, 0.7f);

            _motorLoop.clip = AudioDirector.Instance != null ? AudioDirector.Instance.Clip("lift_motor") : null;
            if (_motorLoop.clip != null) _motorLoop.Play();

            int steps = Mathf.Max(1, Mathf.Abs(floor - CurrentFloor));
            float perStep = Mathf.Clamp(2.6f / steps, 0.16f, 0.9f);
            int dir = floor > CurrentFloor ? 1 : -1;
            int f = CurrentFloor;

            while (f != floor)
            {
                f += dir;
                Indicator.SetFloor(f);
                float t = 0f;
                while (t < perStep)
                {
                    t += Time.deltaTime;
                    _motorLoop.volume = Mathf.Lerp(_motorLoop.volume, 0.55f, Time.deltaTime * 4f);
                    LastLift.Player.PlayerRig.Instance?.Shake.AddBump(0.004f);
                    yield return null;
                }
            }

            // deceleration and settle
            float settle = 0f;
            while (settle < 0.45f)
            {
                settle += Time.deltaTime;
                _motorLoop.volume = Mathf.Lerp(_motorLoop.volume, 0f, Time.deltaTime * 3f);
                yield return null;
            }
            _motorLoop.Stop();

            CurrentFloor = floor;
            IsMoving = false;
            Indicator.SetFloor(floor);
            Indicator.SetTarget(floor);

            AudioDirector.Instance?.PlayAt("lift_arrive", transform.position, 0.85f);
            LastLift.Player.PlayerRig.Instance?.Shake.AddBump(0.22f);

            yield return new WaitForSeconds(0.35f);
            OpenDoors();
            FloorBuilder.OnArrived(floor);
        }

        public void OpenDoors()
        {
            if (_doorsLocked) return;
            Doors.Open();
        }

        public void CloseDoors()
        {
            Doors.Close();
        }

        public void SoundAlarm()
        {
            AudioDirector.Instance?.Play2D("alarm_bell", 0.7f);
            _alarmActive = true;
            StartCoroutine(StopAlarmAfter(3.2f));
        }

        IEnumerator StopAlarmAfter(float s)
        {
            yield return new WaitForSeconds(s);
            _alarmActive = false;
            if (_emergencyLight != null) _emergencyLight.intensity = 0f;
        }

        public void EmergencyStop()
        {
            if (_moveRoutine != null) { StopCoroutine(_moveRoutine); _moveRoutine = null; }
            IsMoving = false;
            if (_motorLoop != null) _motorLoop.Stop();
            _alarmActive = true;
            AudioDirector.Instance?.Play2D("alarm_bell", 0.85f);
            LastLift.Player.PlayerRig.Instance?.Shake.AddBump(0.5f);
            HUD.Instance?.Toast(Loc.Get("hud.estop"));
            StartCoroutine(StopAlarmAfter(4.5f));
        }

        /// <summary>Used by the Horror Director for scripted light failures.</summary>
        public void SetMainLight(float intensity, Color? color = null)
        {
            if (_mainLight == null) return;
            _mainLight.intensity = intensity;
            if (color.HasValue) _mainLight.color = color.Value;
            if (_mainLampRenderer != null)
            {
                var mr = _mainLampRenderer;
                var mat = mr.material;
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", (color ?? new Color(0.92f, 0.95f, 1f)) * Mathf.Max(0.02f, intensity * 1.6f));
            }
        }

        public void SetEmergencyLight(float intensity)
        {
            if (_emergencyLight != null) _emergencyLight.intensity = intensity;
        }

        public Light MainLight => _mainLight;
        public Light EmergencyLight => _emergencyLight;
    }
}
