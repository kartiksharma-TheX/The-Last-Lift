using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Audio;
using LastLift.World;
using LastLift.Player;

namespace LastLift.Horror
{
    /// <summary>
    /// Adaptive horror director. Watches how the player actually plays and drives a
    /// 0-100 fear value, then picks paranormal events that fit the current state.
    /// The mix targets 25% psychological, 20% atmospheric, 15% environmental,
    /// 15% intelligent enemy, 10% narrative, 10% unpredictable, 5% jumpscare.
    /// </summary>
    public class HorrorDirector : MonoBehaviour
    {
        public static HorrorDirector Instance { get; private set; }

        public float Fear { get; private set; }
        public string LastEventId { get; private set; } = "";
        public int EventsFired { get; private set; }

        // observed player behaviour
        float _exploreSpeedAvg;
        float _flashlightOnRatio;
        float _timeSinceScare;
        float _timeSinceEvent;
        float _hidingRatio;
        int _recentEvents;
        readonly List<string> _recentIds = new List<string>();
        readonly HashSet<string> _firedOnce = new HashSet<string>();

        float _nextEventIn;
        Coroutine _activeRoutine;
        ElevatorController _lift;
        PlayerRig _rig;
        GameObject _shadowFigure;
        float _phantomWeight;

        public static HorrorDirector Create(Transform parent, PlayerRig rig, ElevatorController lift)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("HorrorDirector");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<HorrorDirector>();
            d._rig = rig;
            d._lift = lift;
            d.Fear = 12f;
            d._nextEventIn = 14f;
            Instance = d;
            return d;
        }

        void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dt = Time.deltaTime;
            _timeSinceScare += dt;
            _timeSinceEvent += dt;

            ObservePlayer(dt);
            TickFear(dt);

            _nextEventIn -= dt;
            if (_nextEventIn <= 0f)
            {
                Fire(ChooseEvent());
                // Fear regulates cadence: calm players get more events, terrified ones get relief.
                float baseGap = Mathf.Lerp(30f, 11f, Fear / 100f);
                _nextEventIn = baseGap * Random.Range(0.7f, 1.5f);
            }

            UpdatePhantomWeight(dt);
        }

        void ObservePlayer(float dt)
        {
            if (_rig == null) return;
            float k = dt * 0.35f;
            _exploreSpeedAvg = Mathf.Lerp(_exploreSpeedAvg, _rig.Mover.Speed01, k);
            _flashlightOnRatio = Mathf.Lerp(_flashlightOnRatio, _rig.Flashlight.IsOn ? 1f : 0f, k);
            _hidingRatio = Mathf.Lerp(_hidingRatio, _rig.Mover.IsCrouching ? 1f : 0f, k);
        }

        void TickFear(float dt)
        {
            float target = 18f;
            target += _exploreSpeedAvg * 12f;          // rushing through spaces is unsettling
            target += (1f - _flashlightOnRatio) * 14f; // darkness raises tension
            target -= _hidingRatio * 6f;               // hiding calms the player
            target -= Mathf.Clamp(_timeSinceScare * 1.2f, 0f, 22f);
            if (_rig != null && _rig.Flashlight.Battery01 < 0.2f) target += 10f;
            if (_lift != null && _lift.IsMoving) target += 4f;

            Fear = Mathf.MoveTowards(Fear, Mathf.Clamp(target, 0f, 100f), dt * 4.5f);
        }

        void UpdatePhantomWeight(float dt)
        {
            if (_lift == null) return;
            if (Mathf.Abs(_phantomWeight) > 0.1f)
                _lift.SetPhantomWeight(_phantomWeight);
            _phantomWeight = Mathf.Lerp(_phantomWeight, 0f, dt * 0.35f);
        }

        // ------------------------------------------------------------- selection
        ParanormalEventDef ChooseEvent()
        {
            var pool = new List<ParanormalEventDef>();
            float total = 0f;
            foreach (var e in ParanormalEventLibrary.All)
            {
                if (e.OneShotPerRun && _firedOnce.Contains(e.Id)) continue;
                if (e.FearThreshold > Fear) continue;
                if (_recentIds.Contains(e.Id)) continue;
                // Fear gates the harsh categories: jumpscares only at high fear.
                if (e.Category == EventCategory.Physical && Fear < 45f) continue;
                pool.Add(e);
                total += e.Weight;
            }
            if (pool.Count == 0) return ParanormalEventLibrary.ById("light_flicker");

            float pick = Random.Range(0f, total);
            foreach (var e in pool)
            {
                pick -= e.Weight;
                if (pick <= 0f) return e;
            }
            return pool[pool.Count - 1];
        }

        public void Fire(string id)
        {
            var def = ParanormalEventLibrary.ById(id);
            if (def != null) Fire(def);
        }

        public void Fire(ParanormalEventDef def)
        {
            if (def == null) return;
            LastEventId = def.Id;
            EventsFired++;
            _timeSinceEvent = 0f;
            _timeSinceScare = 0f;
            if (def.OneShotPerRun) _firedOnce.Add(def.Id);

            _recentIds.Add(def.Id);
            if (_recentIds.Count > 7) _recentIds.RemoveAt(0);

            if (!string.IsNullOrEmpty(def.ClipKey))
            {
                Vector3 at = _rig != null ? _rig.transform.position : Vector3.zero;
                AudioDirector.Instance?.PlayAt(def.ClipKey, at + Random.insideUnitSphere * 3f, 0.7f, Random.Range(0.92f, 1.06f), 30f);
            }

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunEffect(def));
        }

        // --------------------------------------------------------------- effects
        IEnumerator RunEffect(ParanormalEventDef def)
        {
            switch (def.Category)
            {
                case EventCategory.Reflection: yield return Reflection(def); break;
                case EventCategory.Weight: yield return WeightEvent(def); break;
                case EventCategory.Light: yield return LightEvent(def); break;
                case EventCategory.Audio: yield return AudioEvent(def); break;
                case EventCategory.Architecture: yield return ArchitectureEvent(def); break;
                case EventCategory.Identity: yield return IdentityEvent(def); break;
                case EventCategory.Technology: yield return TechnologyEvent(def); break;
                case EventCategory.Physical: yield return PhysicalEvent(def); break;
            }
        }

        IEnumerator Reflection(ParanormalEventDef def)
        {
            var mirror = _lift != null ? _lift.Mirror : null;
            if (mirror == null) yield break;

            float strength = def.Id == "reflection_desync" ? 0.12f
                           : def.Id == "mirror_turns_head" ? 0.30f
                           : 0.20f;
            mirror.DesyncStrength = strength;
            if (def.Id == "reflection_blackout") mirror.ReflectionBrightness = 0.05f;
            if (def.Id == "mirror_fog") mirror.ReflectionBrightness = 0.35f;
            if (def.Id == "reflection_extra_person") SpawnShadowFigure(1.6f, 4f);

            AddFear(6f);
            yield return new WaitForSeconds(def.Duration);

            mirror.DesyncStrength = 0f;
            mirror.ReflectionBrightness = 1f;
        }

        IEnumerator WeightEvent(ParanormalEventDef def)
        {
            if (_lift == null) yield break;
            switch (def.Id)
            {
                case "weight_phantom_73kg":
                    _phantomWeight = 73f;
                    _lift.SetPhantomWeight(73f);
                    _lift.Heartbeats = 2;
                    _lift.VisiblePersons = 0;
                    _lift.ThermalSignals = 0;
                    _lift.IdentityStatus = "UNKNOWN";
                    LastLift.UI.HUD.Instance?.Toast("SENSOR: 73 KG UNACCOUNTED");
                    AddFear(14f);
                    break;
                case "weight_creep":
                    for (float t = 0f; t < def.Duration; t += 0.5f)
                    {
                        _lift.SetPhantomWeight(Mathf.Lerp(0f, 24f, t / def.Duration));
                        yield return new WaitForSeconds(0.5f);
                    }
                    break;
                case "weight_overload":
                    _lift.SetPhantomWeight(240f);
                    _lift.SoundAlarm();
                    AddFear(18f);
                    break;
                case "heartbeat_extra":
                    _lift.Heartbeats = 2;
                    _lift.VisiblePersons = 1;
                    AudioDirector.Instance?.Play2D("heartbeat_slow", 0.55f);
                    AddFear(10f);
                    break;
                case "thermal_phantom":
                    _lift.ThermalSignals = 2;
                    _lift.VisiblePersons = 1;
                    AddFear(9f);
                    break;
                case "counter_flicker_12":
                    for (int i = 0; i < 6; i++)
                    {
                        _lift.VisiblePersons = (i % 2 == 0) ? 12 : 0;
                        yield return new WaitForSeconds(0.35f);
                    }
                    _lift.VisiblePersons = 0;
                    AddFear(12f);
                    break;
            }
            yield return new WaitForSeconds(Mathf.Max(0f, def.Duration - 1f));
            if (_lift != null)
            {
                _lift.SetPhantomWeight(0f);
                _lift.Heartbeats = 0;
                _lift.ThermalSignals = 0;
                _lift.IdentityStatus = "UNKNOWN";
            }
        }

        IEnumerator LightEvent(ParanormalEventDef def)
        {
            if (_lift == null) yield break;
            float baseIntensity = _lift.MainLight != null ? _lift.MainLight.intensity : 1.5f;

            switch (def.Id)
            {
                case "light_flicker":
                    for (float t = 0f; t < def.Duration; t += 0.07f)
                    {
                        _lift.SetMainLight(Random.value < 0.5f ? 0.15f : baseIntensity);
                        yield return new WaitForSeconds(0.07f);
                    }
                    break;
                case "light_kill":
                    _lift.SetMainLight(0f);
                    _lift.SetEmergencyLight(0.9f);
                    yield return new WaitForSeconds(def.Duration);
                    _lift.SetEmergencyLight(0f);
                    break;
                case "light_red_only":
                    _lift.SetMainLight(0f, new Color(0.9f, 0.2f, 0.15f));
                    _lift.SetEmergencyLight(2.0f);
                    yield return new WaitForSeconds(def.Duration);
                    _lift.SetEmergencyLight(0f);
                    break;
                case "light_strobe":
                    for (int i = 0; i < 14; i++)
                    {
                        _lift.SetMainLight(Random.value < 0.5f ? 0f : baseIntensity * 1.4f);
                        yield return new WaitForSeconds(0.11f);
                    }
                    break;
                case "light_shadow_walk":
                    SpawnShadowFigure(4.5f, def.Duration);
                    break;
                case "light_cold_blue":
                    _lift.SetMainLight(baseIntensity * 0.6f, new Color(0.55f, 0.70f, 1f));
                    yield return new WaitForSeconds(def.Duration);
                    break;
                case "light_flashlight_die":
                    _rig?.Flashlight.ForceOff(def.Duration);
                    AddFear(11f);
                    break;
                case "light_under_door":
                    _lift.SetEmergencyLight(1.2f);
                    break;
            }

            yield return new WaitForSeconds(def.Duration);
            _lift.SetMainLight(baseIntensity, new Color(0.93f, 0.96f, 1f));
            AddFear(5f);
        }

        IEnumerator AudioEvent(ParanormalEventDef def)
        {
            AddFear(def.Id == "distant_scream" ? 12f : 4f);
            if (def.Id == "radio_false_sarah")
                LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.sarah_do_not_open"));
            if (def.Id == "whisper_name")
                LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.whisper_elias"));
            if (def.Id == "phone_ring")
                _lift?.SoundAlarm();
            yield return new WaitForSeconds(def.Duration);
            LastLift.UI.HUD.Instance?.SetSubtitle("");
        }

        IEnumerator ArchitectureEvent(ParanormalEventDef def)
        {
            switch (def.Id)
            {
                case "door_opens_alone":
                    _lift?.OpenDoors();
                    AddFear(10f);
                    break;
                case "nonexistent_floor_call":
                    LastLift.UI.HUD.Instance?.Toast("EMERGENCY CALL: FLOOR 00 — NO SUCH FLOOR");
                    AudioDirector.Instance?.Play2D("phone_ring", 0.6f);
                    AddFear(9f);
                    break;
                case "corridor_extends":
                    LastLift.UI.HUD.Instance?.Toast("THE CORRIDOR IS LONGER THAN IT WAS");
                    AddFear(13f);
                    break;
                case "apt_number_changes":
                    LastLift.UI.HUD.Instance?.Toast("APARTMENT 5204  →  5204  →  0404");
                    AddFear(8f);
                    break;
                case "room_disappears":
                    AddFear(16f);
                    break;
            }
            yield return new WaitForSeconds(def.Duration);
        }

        IEnumerator IdentityEvent(ParanormalEventDef def)
        {
            switch (def.Id)
            {
                case "id_card_mismatch":
                    LastLift.UI.HUD.Instance?.Toast("ID: ELIAS WARD — ISSUED 2023 — DECEASED 2023");
                    AddFear(12f);
                    break;
                case "medical_record_second":
                    LastLift.UI.HUD.Instance?.Toast("PATIENT FILE 2 OF 2 — ELIAS WARD");
                    AddFear(11f);
                    break;
                case "voice_imitation":
                    LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.other_elias"));
                    AddFear(15f);
                    break;
                case "dispatch_desync":
                    LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.sarah_desync"));
                    AddFear(10f);
                    break;
                case "photo_extra_person":
                    LastLift.UI.HUD.Instance?.Toast("SECURITY PHOTO: 2 PERSONS IN FRAME. 1 SIGNATURE.");
                    AddFear(9f);
                    break;
                case "name_on_wall":
                    AddFear(7f);
                    break;
            }
            yield return new WaitForSeconds(def.Duration);
            LastLift.UI.HUD.Instance?.SetSubtitle("");
        }

        IEnumerator TechnologyEvent(ParanormalEventDef def)
        {
            LastLift.UI.HUD.Instance?.Toast("CCTV 47-B  //  TIMESTAMP +00:07:12 AHEAD OF LIVE");
            AddFear(13f);
            yield return new WaitForSeconds(def.Duration);
        }

        IEnumerator PhysicalEvent(ParanormalEventDef def)
        {
            switch (def.Id)
            {
                case "cabin_vibration":
                    for (int i = 0; i < 10; i++) { _rig?.Shake.AddBump(0.05f); yield return new WaitForSeconds(0.12f); }
                    break;
                case "door_slam":
                    _lift?.CloseDoors();
                    _rig?.Shake.AddBump(0.55f);
                    AddFear(20f);
                    break;
                case "lift_stops_between":
                    _lift?.EmergencyStop();
                    AddFear(16f);
                    break;
                case "ceiling_movement":
                    for (int i = 0; i < 4; i++)
                    {
                        AudioDirector.Instance?.PlayAt("step_ceiling", _rig != null ? _rig.transform.position + Vector3.up * 2.4f : Vector3.zero, 0.8f, Random.Range(0.9f, 1.1f), 12f);
                        yield return new WaitForSeconds(0.6f);
                    }
                    AddFear(11f);
                    break;
                case "false_survivor":
                    LastLift.UI.HUD.Instance?.Toast("PASSENGER AT DOOR: IDENTITY UNVERIFIED");
                    AddFear(14f);
                    break;
            }
            yield return new WaitForSeconds(def.Duration);
        }

        void SpawnShadowFigure(float distance, float lifetime)
        {
            if (_rig == null) return;
            if (_shadowFigure != null) Destroy(_shadowFigure);

            var go = new GameObject("ShadowFigure");
            go.transform.SetParent(transform, false);
            Vector3 dir = _rig.Cam != null ? _rig.Cam.transform.forward : Vector3.forward;
            Vector3 pos = _rig.transform.position + dir * distance + Vector3.up * 0.9f;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-dir);

            var body = MeshKit.Spawn("body", MeshKit.Cylinder(0.22f, 2.05f, 10),
                MaterialKit.Flat("shadow", new Color(0.01f, 0.01f, 0.012f), 0f), go.transform,
                new Vector3(0f, 0.35f, 0f), default, false);
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _shadowFigure = go;
            Destroy(go, lifetime);
        }

        public void AddFear(float amount)
        {
            Fear = Mathf.Clamp(Fear + amount, 0f, 100f);
            _timeSinceScare = 0f;
        }

        public void ResetCadence()
        {
            _nextEventIn = 12f;
            _recentIds.Clear();
        }
    }
}
