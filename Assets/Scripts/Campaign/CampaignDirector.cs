using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using LastLift.Core;
using LastLift.World;
using LastLift.Gameplay;
using LastLift.AI;
using LastLift.Horror;
using LastLift.UI;
using LastLift.Player;

namespace LastLift.Campaign
{
    /// <summary>
    /// Drives the whole campaign — Prologue through Chapter 10 and the final
    /// decision — on top of the session-1 systems without modifying them:
    /// chapter progression, floor-bound prop streaming, passenger verification
    /// encounters, the Occupant's scripted appearances, identity shards, the
    /// dispatch offer for the thirteenth floor and the ending choice.
    ///
    /// State that must survive save/continue lives on SaveData flags; spawn
    /// guards are session-local because the world objects themselves persist.
    /// </summary>
    public class CampaignDirector : MonoBehaviour
    {
        public static CampaignDirector Instance { get; private set; }

        public int Chapter { get; private set; }

        GameManager _gm;
        bool _begun;
        int _lastFloor = int.MinValue;
        bool _hadPower;

        // session-local spawn guards
        bool _spPower, _spSensors, _spCctv, _spCh5, _spMed39, _spEv64, _spPump;
        bool _spEntrance, _labBound;
        bool _chaseOn;
        readonly List<BreakerPuzzle> _puzzles = new List<BreakerPuzzle>();
        readonly List<IdentityShard> _shardComps = new List<IdentityShard>();
        readonly HashSet<string> _shardsSpawned = new HashSet<string>();
        readonly List<Bound> _bound = new List<Bound>();

        // encounter bookkeeping
        bool _enc1, _enc2, _enc3, _enc4;

        // choice bookkeeping
        bool _asked13, _asking13, _asking72, _askingFinal;
        float _retry13At;

        // objective reminders
        float _nextReminder;
        string _objEn = "", _objHi = "";

        class Bound
        {
            public int Floor;
            public GameObject Go;
        }

        struct ShardDef
        {
            public string Id;
            public int Chapter;
            public int Floor;
            public Vector3 Pos;
            public bool InApartment;
        }

        // twelve memory patterns — id_11 / id_12 live in the Resonance Lab itself
        static readonly ShardDef[] Shards =
        {
            new ShardDef { Id = "id_01", Chapter = 1, Floor = 52, Pos = new Vector3(62.4f, 1.35f, 1.9f), InApartment = true },
            new ShardDef { Id = "id_02", Chapter = 2, Floor = 47, Pos = new Vector3(-1.55f, 1.10f, 8.6f) },
            new ShardDef { Id = "id_03", Chapter = 3, Floor = 33, Pos = new Vector3(1.45f, 1.10f, 7.6f) },
            new ShardDef { Id = "id_04", Chapter = 4, Floor = 39, Pos = new Vector3(-1.45f, 1.10f, 7.6f) },
            new ShardDef { Id = "id_05", Chapter = 5, Floor = 19, Pos = new Vector3(1.45f, 1.10f, 9.55f) },
            new ShardDef { Id = "id_06", Chapter = 6, Floor = 13, Pos = new Vector3(-1.50f, 1.10f, 4.2f) },
            new ShardDef { Id = "id_07", Chapter = 6, Floor = 13, Pos = new Vector3(1.50f, 1.10f, 7.4f) },
            new ShardDef { Id = "id_08", Chapter = 7, Floor = 64, Pos = new Vector3(0f, 1.10f, 8.2f) },
            new ShardDef { Id = "id_09", Chapter = 8, Floor = -4, Pos = new Vector3(-1.40f, 1.10f, 6.6f) },
            new ShardDef { Id = "id_10", Chapter = 8, Floor = -4, Pos = new Vector3(1.40f, 1.10f, 7.2f) },
        };

        // ---------------------------------------------------------------- lifecycle

        void Start()
        {
            Instance = this;
            _gm = GameManager.Instance;
            if (_gm != null) _gm.StateChanged += OnState;
        }

        void OnDestroy()
        {
            if (_gm != null) _gm.StateChanged -= OnState;
            if (Instance == this) Instance = null;
        }

        void OnState(GameState s)
        {
            // Pause/resume also passes through Playing — only a fresh
            // new-game or continue may (re)start the run.
            if (s == GameState.Playing)
            {
                if (!_begun) BeginRun();
            }
            else if (s == GameState.MainMenu || s == GameState.Ended)
            {
                _begun = false;
            }
        }

        void BeginRun()
        {
            _gm = GameManager.Instance;
            if (_gm == null) return;
            _begun = true;

            // A save that already reached an ending must not resume into the
            // locked-down post-decision state: reopen the decision instead.
            if (!string.IsNullOrEmpty(_gm.Data.endingUnlocked))
            {
                _gm.Data.endingUnlocked = "";
                _gm.Data.flags.Remove("final_decision");
                _askingFinal = false;
                var lift0 = ElevatorController.Instance;
                if (lift0 != null)
                {
                    lift0.SetDoorsLocked(false);
                    lift0.SetMainLight(1f, new Color(0.92f, 0.95f, 0.88f));
                    lift0.SetEmergencyLight(0.15f);
                }
            }

            Chapter = Mathf.Clamp(_gm.Data.chapter, 0, 10);
            _lastFloor = CurrentFloor;
            _hadPower = _gm.HasFlag("power_restored");

            var root = WorldBuilder.RootTransform;
            Apartment5204.MaybeBuild(root, Chapter);
            BindEntrance();
            ResonanceLab.MaybeBuild(root, _gm.HasFlag("drained") && Chapter >= 9);

            SyncVerificationQueue();
            EnsureShards(Chapter);

            if (Chapter == 0 && !_gm.HasFlag("prologue_intro")) StartCoroutine(Intro());

            EnterChapter(Chapter, true);
            OnFloor(CurrentFloor);
            StartCoroutine(SyncSavedFloor());
            _nextReminder = Time.unscaledTime + 45f;

            Debug.Log("[Campaign] run started at chapter " + Chapter +
                      " floor " + CurrentFloor);
        }

        int CurrentFloor
        {
            get
            {
                var lift = ElevatorController.Instance;
                return lift != null ? lift.CurrentFloor : 47;
            }
        }

        // ---------------------------------------------------------------- per-frame

        void Update()
        {
            if (!_begun || _gm == null || _gm.State != GameState.Playing) return;

            var lift = ElevatorController.Instance;
            if (lift == null) return;

            int f = lift.CurrentFloor;
            if (f != _lastFloor)
            {
                _lastFloor = f;
                OnFloor(f);
            }

            bool power = _gm.HasFlag("power_restored");
            if (power && !_hadPower)
            {
                _hadPower = true;
                PowerRestoredBeat();
            }

            EvaluateProgress();
            PollEncounters();
            PollChoices();

            if (Time.unscaledTime >= _nextReminder && !ChoiceUI.Visible)
            {
                _nextReminder = Time.unscaledTime + 45f;
                if (!string.IsNullOrEmpty(_objEn))
                    CampaignText.Note(_objEn, _objHi, 4.5f);
            }
        }

        // ---------------------------------------------------------------- floors

        void OnFloor(int f)
        {
            if (_gm == null) return;
            RefreshBindings(f);
            _gm.SetFlag("visited_" + (f < 0 ? "b" + (-f) : f.ToString()));

            if (f == 52)
            {
                Apartment5204.MaybeBuild(WorldBuilder.RootTransform, Chapter);
                BindEntrance();
                if (Chapter >= 1 && !_gm.HasFlag("apt52_seen"))
                {
                    _gm.SetFlag("apt52_seen");
                    LastLift.Audio.AudioDirector.Instance?.Play2D("music_box", 0.5f, 0.85f);
                    CampaignText.Say(
                        "Somewhere inside the walls, a music box finishes a birthday song.",
                        "दीवारों के पीछे कहीं, संगीत बॉक्स जन्मदिन का गीत खत्म करता है।");
                }
            }

            if (f == 13 && Chapter >= 6 && !_gm.HasFlag("f13fx"))
            {
                _gm.SetFlag("f13fx");
                HorrorDirector.Instance?.Fire("nonexistent_floor_call");
                HorrorDirector.Instance?.AddFear(16f);
            }

            if (f == -4 && Chapter >= 8 && !_gm.HasFlag("b4fx"))
            {
                _gm.SetFlag("b4fx");
                HorrorDirector.Instance?.Fire("light_cold_blue");
            }

            if (f == 47 && Chapter == 10 && !_gm.HasFlag("final_summary"))
            {
                _gm.SetFlag("final_summary");
                var d = _gm.Data;
                CampaignText.Note(
                    "SARAH: " + d.acceptedPassengers.Count + " accepted, " +
                    d.rejectedPassengers.Count + " rejected, " +
                    d.collectedIdentities.Count + "/12 identities recovered. Decide.",
                    "सारा: " + d.acceptedPassengers.Count + " स्वीकार, " +
                    d.rejectedPassengers.Count + " अस्वीकार, " +
                    d.collectedIdentities.Count + "/12 पहचान मिली। फ़ैसला करो।", 7f);
            }

            if (f == 19 && Chapter == 5 && !_gm.HasFlag("ch5_power")) ActivateChase();
            if (f != 19 && _chaseOn)
            {
                OccupantAI.Instance?.Deactivate();
                _chaseOn = false;
            }

            TrySpawnForFloor(f);

            // dressing swapped → new renderers may still carry procedural materials
            LastLift.Core.PBRUpgrade.UpgradeAll();
        }

        void Bind(int floor, GameObject go)
        {
            if (go == null) return;
            _bound.Add(new Bound { Floor = floor, Go = go });
            go.SetActive(floor == CurrentFloor);
        }

        void RefreshBindings(int floor)
        {
            foreach (var b in _bound)
                if (b.Go != null) b.Go.SetActive(b.Floor == floor);
        }

        void BindEntrance()
        {
            if (_spEntrance || Apartment5204.Entrance == null) return;
            _spEntrance = true;
            Bind(52, Apartment5204.Entrance.gameObject);
        }

        /// <summary>Title-screen chapter select: flag every prerequisite, put the
        /// rig in play and enter the chosen chapter immediately.</summary>
        public void JumpToChapter(int n)
        {
            n = Mathf.Clamp(n, 0, 10);
            if (_gm == null) return;

            string[] gates =
            {
                "power_restored", "visited_52", "apt_5204_read", "evelyn",
                "sensors_repaired", "fake_thomas", "saw_future", "daniel",
                "medical_evidence", "maya", "ch5_power", "visited_13",
                "visited_64", "visited_72", "other_elias", "drained",
                "confession", "separator"
            };
            for (int i = 0; i < gates.Length; i++) _gm.SetFlag(gates[i]);
            _gm.Data.chapter = Mathf.Max(_gm.Data.chapter, n);
            _gm.SaveNow();

            if (_gm.State != GameState.Playing)
            {
                _gm.SetState(GameState.Playing);
                var rig = PlayerRig.Instance;
                if (rig != null)
                {
                    rig.Teleport(new Vector3(0f, 0.08f, -0.10f), 0f, 0f);
                    rig.SetActive(true);
                }
                HUD.Instance?.HideMainMenu();
            }

            EnterChapter(n, false);

            int[] floorByChapter = { 47, 52, 47, 33, 39, 19, 13, 64, -4, 47, 47 };
            ElevatorController.Instance?.RequestFloor(floorByChapter[Mathf.Clamp(n, 0, 10)]);
        }

        GameObject _glbProps;

        /// <summary>Per-floor photoreal GLB dressing; rebuilt on every floor
        /// change so nothing leaks between landings.</summary>
        void SpawnGlbs(int f, Transform root)
        {
            if (_glbProps != null) UnityEngine.Object.Destroy(_glbProps);
            _glbProps = new GameObject("glb_props_f" + f);
            var P = _glbProps.transform;

            if (f == 47)
            {
                // Side door in the landing wall — the way out to the Doraemon
                // neighborhood (house, gully, store, lake; statues stand at
                // the shore there — see NeighborhoodArea).
                WarpDoor.Spawn(P, new Vector3(1.60f, 1.05f, 6.0f),
                               new Vector3(0.20f, 2.10f, 1.05f),
                               new Vector3(0f, 0.05f, 61.5f), 0f, "hood");
                var wood = PhotoKit.Surface("wood_door", new Color(0.80f, 0.76f, 0.70f), 0.30f, 0f);
                var frame = MaterialKit.Flat("hood_frame", new Color(0.26f, 0.18f, 0.11f), 0.25f);
                MeshKit.Spawn("hood_frame", MeshKit.Box(new Vector3(0.12f, 2.30f, 1.30f)),
                              frame, P, new Vector3(1.65f, 1.15f, 6.0f));
                MeshKit.Spawn("hood_door", MeshKit.Box(new Vector3(0.08f, 2.10f, 1.05f)),
                              wood, P, new Vector3(1.60f, 1.05f, 6.0f));
                MeshKit.Spawn("hood_exit", MeshKit.Box(new Vector3(0.06f, 0.34f, 1.00f)),
                              MaterialKit.Emissive("hood_exit", new Color(0.2f, 0.9f, 0.4f)),
                              P, new Vector3(1.58f, 2.55f, 6.0f));
                var tag = new GameObject("hood_exit_tag");
                tag.transform.SetParent(P, false);
                tag.transform.position = new Vector3(1.54f, 2.55f, 6.0f);
                tag.transform.eulerAngles = new Vector3(0f, -90f, 0f);
                var tm = tag.AddComponent<TextMesh>();
                tm.text = "EXIT";
                tm.font = LastLift.UI.FontKit.Get();
                tm.fontSize = 90;
                tm.characterSize = 0.07f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.05f, 0.20f, 0.08f);
                var tmr = tag.GetComponent<MeshRenderer>();
                if (tmr != null && tm.font != null) tmr.sharedMaterial = tm.font.material;
            }

            if (f == 33) // security HQ: desk, camera, radio, alarm
            {
                GLBLoader.Spawn("desk", P, new Vector3(0.85f, 0f, 6.6f), 0f);
                GLBLoader.Spawn("boombox", P, new Vector3(1.55f, 0f, 7.05f), 40f);
                GLBLoader.Spawn("radio", P, new Vector3(0.15f, 0f, 7.15f), -15f, 0.85f);
                GLBLoader.Spawn("secam", P, new Vector3(1.5f, 2.26f, 3.1f), -135f, 0.9f);
                GLBLoader.Spawn("fire_alarm", P, new Vector3(-1.66f, 1.52f, 2.9f), 90f, 0.8f);
            }
            else if (f == 39) // medical: records drawer
            {
                GLBLoader.Spawn("drawer", P, new Vector3(-1.30f, 0f, 7.4f), 0f);
            }
            else if (f == 19) // renovation floor: generator, cone, crates, helmet
            {
                GLBLoader.Spawn("generator", P, new Vector3(-1.05f, 0f, 7.7f), 25f);
                GLBLoader.Spawn("cone", P, new Vector3(1.25f, 0f, 3.6f), 0f);
                GLBLoader.Spawn("crate", P, new Vector3(1.30f, 0f, 8.6f), 15f);
                GLBLoader.Spawn("helmet", P, new Vector3(1.30f, 0.56f, 8.6f), 40f, 0.8f);
            }
            else if (f == -4) // B4
            {
                GLBLoader.Spawn("wetsign", P, new Vector3(1.15f, 0f, 4.3f), -25f);
            }
            else if (f == 47) // lobby: extinguisher by the cabin wall
            {
                GLBLoader.Spawn("extinguisher", P, new Vector3(1.62f, 0f, 10.5f), 0f);
            }
            else if (f == 64) // luxury landing: side table + vase
            {
                GLBLoader.Spawn("side_table", P, new Vector3(-1.35f, 0f, 7.1f), 0f);
                GLBLoader.Spawn("vase", P, new Vector3(-1.35f, 0.51f, 7.1f), 0f, 0.9f);
            }
        }

        void TrySpawnForFloor(int f)
        {
            var root = WorldBuilder.RootTransform;
            if (root == null) return;
            SpawnGlbs(f, root);

            if (f == 47 && Chapter == 0 && !_spPower)
            {
                _spPower = true;
                var p = BreakerPuzzle.Spawn(root, new Vector3(1.70f, 1.30f, 6.6f), -90f,
                    "power", 5, "MAIN POWER — RESTORE IN ORDER",
                    "मुख्य बिजली — क्रम में बहाल करो", OnPowerSolved);
                _puzzles.Add(p);
                Bind(47, p.gameObject);
            }

            if (f == 47 && Chapter == 2 && !_spSensors)
            {
                _spSensors = true;
                var p = BreakerPuzzle.Spawn(root, new Vector3(-1.70f, 1.30f, 5.0f), 90f,
                    "sensors", 4, "PASSENGER SENSORS — RECALIBRATE",
                    "पैसेंजर सेंसर — फिर से कैलिब्रेट", OnSensorsSolved);
                _puzzles.Add(p);
                Bind(47, p.gameObject);
            }

            if (f == 33 && Chapter >= 3 && !_spCctv)
            {
                _spCctv = true;
                var m = CCTVMonitor.Spawn(root, new Vector3(2.35f, 1.30f, 4.4f), -25f);
                if (m != null) Bind(33, m.gameObject);
            }

            if (f == 39 && Chapter == 4 && !_spMed39)
            {
                _spMed39 = true;
                var ev = EvidencePickup.Spawn(root, new Vector3(-1.70f, 1.45f, 6.2f), 90f,
                    "medical_evidence",
                    "Medical record: ELIAS WARD, admitted 2023 after the resonance accident. Signed by Dr. A. Vale. The photograph is you — dated six years before you were hired.",
                    "मेडिकल रिकॉर्ड: एलियस वार्ड, 2023 में रेज़ोनेंस दुर्घटना के बाद भर्ती। डॉ. ए. वेल ने हस्ताक्षर किए। तस्वीर तुम्हारी है — तुम्हारी नियुक्ति से छह साल पहले की।",
                    "doc");
                if (ev != null) Bind(39, ev.gameObject);
            }

            if (f == 19 && Chapter == 5 && !_spCh5)
            {
                _spCh5 = true;
                var p = BreakerPuzzle.Spawn(root, new Vector3(1.70f, 1.30f, 7.8f), -90f,
                    "ch5grid", 5, "CORRIDOR GRID — RESTORE",
                    "कॉरिडोर ग्रिड — बहाल करो", OnCh5Solved);
                _puzzles.Add(p);
                Bind(19, p.gameObject);
            }

            if (f == 64 && Chapter == 7 && !_spEv64)
            {
                _spEv64 = true;
                var ev = EvidencePickup.Spawn(root, new Vector3(1.70f, 1.45f, 6.0f), -90f,
                    "other_elias_evidence",
                    "Two personnel files for Elias Ward. Same name, same face — different blood type. One of these men has never had a heartbeat.",
                    "एलियस वार्ड की दो कर्मचारी फ़ाइलें। वही नाम, वही चेहरा — अलग ब्लड ग्रुप। इनमें से एक कभी धड़का नहीं है।",
                    "doc");
                if (ev != null) Bind(64, ev.gameObject);
            }

            if (f == -4 && Chapter == 8 && !_spPump)
            {
                _spPump = true;
                var p = BreakerPuzzle.Spawn(root, new Vector3(-1.70f, 1.30f, 5.0f), 90f,
                    "pump", 4, "DRAINAGE PUMP — SEQUENCE",
                    "ड्रेनेज पंप — क्रम", OnPumpSolved);
                _puzzles.Add(p);
                Bind(-4, p.gameObject);
            }

            if (f == -4 && ResonanceLab.Built && ResonanceLab.Container != null && !_labBound)
            {
                _labBound = true;
                Bind(-4, ResonanceLab.Container);
            }
        }

        // ---------------------------------------------------------------- shards

        void EnsureShards(int chapter)
        {
            var root = WorldBuilder.RootTransform;
            if (root == null) return;

            foreach (var s in Shards)
            {
                if (chapter < s.Chapter || _shardsSpawned.Contains(s.Id)) continue;
                if (s.InApartment && !Apartment5204.Built) continue;

                _shardsSpawned.Add(s.Id);
                var comp = IdentityShard.Spawn(root, s.Pos, s.Id);
                if (comp == null) continue;
                _shardComps.Add(comp);
                if (!s.InApartment) Bind(s.Floor, comp.gameObject);
            }
        }

        // ---------------------------------------------------------------- chapters

        void EnterChapter(int c, bool fromSave)
        {
            Chapter = c;
            _gm.Data.chapter = c;
            var lift = ElevatorController.Instance;

            switch (c)
            {
                case 0:
                    SetObjective(
                        "Restore power — the breaker panel is in the corridor outside E-07.",
                        "बिजली बहाल करो — ब्रेकर पैनल कॉरिडोर में है, E-07 के बाहर।");
                    break;

                case 1:
                    SetObjective(
                        "Floor 52. Apartment 5204. Find out what happened at that birthday.",
                        "फ़्लोर 52। अपार्टमेंट 5204। उस जन्मदिन में क्या हुआ, पता लगाओ।");
                    break;

                case 2:
                    if (lift != null && !_gm.HasFlag("sensors_repaired")) lift.SetPhantomWeight(73f);
                    if (!_gm.HasFlag("sensors_repaired"))
                        HorrorDirector.Instance?.Fire("weight_phantom_73kg");
                    SetObjective(
                        "The lift reads +73 kg. Back to 47: repair the passenger sensors.",
                        "लिफ्ट +73 किलो दिखा रही है। 47 पर वापस: पैसेंजर सेंसर ठीक करो।");
                    break;

                case 3:
                    SetObjective(
                        "Floor 33. Security HQ. The CCTV is recording seven minutes ahead.",
                        "फ़्लोर 33। सिक्योरिटी HQ। CCTV सात मिनट आगे का रिकॉर्ड कर रहा है।");
                    break;

                case 4:
                    SetObjective(
                        "Floor 39. Medical centre. Find Maya Singh — and the second record.",
                        "फ़्लोर 39। मेडिकल सेंटर। माया सिंह ढूँढो — और दूसरा रिकॉर्ड।");
                    break;

                case 5:
                    SetObjective(
                        "Floor 19. Restore the corridor power. It is already in there with you.",
                        "फ़्लोर 19। कॉरिडोर की बिजली बहाल करो। वह तुम्हारे साथ अंदर पहले से मौजूद है।");
                    break;

                case 6:
                    SetObjective(
                        "A floor that is not on the panel. Answer dispatch.",
                        "पैनल पर न मौजूद एक मंज़िल। डिस्पैच का जवाब दो।");
                    if (!_asking13 && !_asked13) StartCoroutine(Ask13WhenFree());
                    break;

                case 7:
                    SetObjective(
                        "Floor 64 for evidence. Floor 72 for the man with your face.",
                        "सबूत के लिए फ़्लोर 64। तुम्हारे चेहरे वाले आदमी के लिए फ़्लोर 72।");
                    break;

                case 8:
                    SetObjective(
                        "Basement 4. The water is rising. Restore the drainage pump.",
                        "बेसमेंट 4। पानी बढ़ रहा है। ड्रेनेज पंप बहाल करो।");
                    break;

                case 9:
                    SetObjective(
                        "Find Dr. Vale's confession, then run the memory separator.",
                        "डॉ. वेल की स्वीकारोक्ति ढूँढो, फिर मेमोरी सेपरेटर चलाओ।");
                    ResonanceLab.MaybeBuild(WorldBuilder.RootTransform,
                        _gm.HasFlag("drained") && Chapter >= 9);
                    break;

                case 10:
                    SetObjective(
                        "Back to 47. Account for every survivor. Then decide.",
                        "47 पर वापस। हर बचे हुए का हिसाब लगाओ। फिर फ़ैसला करो।");
                    break;
            }

            EnsureShards(Chapter);
            TrySpawnForFloor(CurrentFloor);
            Debug.Log("[Campaign] chapter " + c + (fromSave ? " (resumed)" : ""));
        }

        void Complete(int c)
        {
            _gm.Data.chapter = c + 1;
            _gm.SaveNow();
            LastLift.Core.OptimizationKit.OnChapterEnd(); // Addressables-style unload
            EnterChapter(c + 1, false);
        }

        void EvaluateProgress()
        {
            switch (Chapter)
            {
                case 0:
                    if (_gm.HasFlag("power_restored")) Complete(0);
                    break;
                case 1:
                    if (_gm.HasFlag("visited_52") && _gm.HasFlag("apt_5204_read") &&
                        Resolved("evelyn_brooks")) Complete(1);
                    break;
                case 2:
                    if (_gm.HasFlag("sensors_repaired") && Resolved("fake_thomas")) Complete(2);
                    break;
                case 3:
                    if (_gm.HasFlag("saw_future") && Resolved("daniel_mercer")) Complete(3);
                    break;
                case 4:
                    if (_gm.HasFlag("medical_evidence") && Resolved("maya_singh")) Complete(4);
                    break;
                case 5:
                    if (_gm.HasFlag("ch5_power")) Complete(5);
                    break;
                case 6:
                    if (_gm.HasFlag("visited_13") && HasId("id_06") && HasId("id_07")) Complete(6);
                    break;
                case 7:
                    if (_gm.HasFlag("visited_64") && _gm.HasFlag("visited_72") &&
                        _gm.HasFlag("other_elias_evidence") && _gm.HasFlag("other_elias_choice"))
                        Complete(7);
                    break;
                case 8:
                    if (_gm.HasFlag("drained")) Complete(8);
                    break;
                case 9:
                    if (_gm.HasFlag("confession") && _gm.HasFlag("separator")) Complete(9);
                    break;
                    // chapter 10 waits for the ending decision
            }
        }

        void SetObjective(string en, string hi)
        {
            _objEn = en;
            _objHi = hi;
            CampaignText.Note(en, hi, 5.5f);
        }

        bool Resolved(string id)
        {
            var d = _gm.Data;
            return d.acceptedPassengers.Contains(id) || d.rejectedPassengers.Contains(id);
        }

        bool HasId(string id)
        {
            return _gm.Data.collectedIdentities.Contains(id);
        }

        // ---------------------------------------------------------------- encounters

        void PollEncounters()
        {
            var pv = PassengerVerification.Instance;
            if (pv == null) return;

            if (pv.EncounterActive)
            {
                if (!ChoiceUI.Visible && pv.Current != null) ShowVerifyChoice(pv);
                return;
            }
            if (ChoiceUI.Visible) return;

            int f = CurrentFloor;

            if (Chapter == 1 && f == 52 && !_enc1 &&
                _gm.HasFlag("apt_5204_read") && !Resolved("evelyn_brooks"))
            {
                _enc1 = true;
                StartEncounter(pv);
                LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.evelyn_1"));
            }
            else if (Chapter == 2 && f == 47 && !_enc2 &&
                     _gm.HasFlag("sensors_repaired") && !Resolved("fake_thomas"))
            {
                _enc2 = true;
                StartEncounter(pv);
                LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.fake_survivor"));
            }
            else if (Chapter == 3 && f == 33 && !_enc3 &&
                     _gm.HasFlag("saw_future") && !Resolved("daniel_mercer"))
            {
                _enc3 = true;
                StartEncounter(pv);
                LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.daniel_1"));
            }
            else if (Chapter == 4 && f == 39 && !_enc4 && !Resolved("maya_singh"))
            {
                _enc4 = true;
                StartEncounter(pv);
                LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.maya_1"));
            }
        }

        void StartEncounter(PassengerVerification pv)
        {
            SyncVerificationQueue();
            pv.StartNextEncounter();
            LastLift.Core.PBRUpgrade.UpgradeAll(); // passenger figure wears woven fabric
        }

        void ShowVerifyChoice(PassengerVerification pv)
        {
            var p = pv.Current;
            if (p == null) return;

            string name = LastLift.Core.Loc.Get(p.NameKey);
            string hint = string.Format(
                "{0} KG · HEART {1} · THERMAL {2} · ID {3}   |   {4}",
                p.WeightKg, p.Heartbeats, p.ThermalSignals, p.IdCardMatch, p.Inconsistency);
            string hintHi = string.Format(
                "{0} किग्रा · हृदय {1} · थर्मल {2} · ID {3}   |   {4}",
                p.WeightKg, p.Heartbeats, p.ThermalSignals, p.IdCardMatch, p.Inconsistency);

            ChoiceUI.Show(name, name,
                new[]
                {
                    CampaignText.Label("ACCEPT — open the doors", "स्वीकार करो — दरवाज़े खोलो"),
                    CampaignText.Label("REJECT — leave them outside", "अस्वीकार करो — बाहर छोड़ो")
                },
                idx =>
                {
                    if (idx == 0) pv.Accept();
                    else pv.Reject();
                },
                hint, hintHi);
        }

        /// <summary>
        /// PassengerVerification rebuilds its encounter queue in a fixed order on
        /// every session start. After a continue, encounters the save already
        /// resolved must be drained from the front of that queue so the right
        /// passenger appears. Reaches into the private queue via reflection
        /// rather than modifying the session-1 file.
        /// </summary>
        static FieldInfo _queueField;

        void SyncVerificationQueue()
        {
            var pv = PassengerVerification.Instance;
            if (pv == null) return;
            if (_queueField == null)
                _queueField = typeof(PassengerVerification).GetField("_queue",
                    BindingFlags.NonPublic | BindingFlags.Instance);
            if (_queueField == null) return;
            if (_queueField.GetValue(pv) is not List<PassengerProfile> q) return;

            while (q.Count > 0 && Resolved(q[0].Id)) q.RemoveAt(0);
        }

        // ---------------------------------------------------------------- choices

        void PollChoices()
        {
            if (ChoiceUI.Visible) return;
            var pv = PassengerVerification.Instance;
            if (pv != null && pv.EncounterActive) return;

            int f = CurrentFloor;

            if (Chapter == 6 && !_gm.HasFlag("visited_13") && !_asked13 &&
                !_asking13 && Time.unscaledTime >= _retry13At)
            {
                StartCoroutine(Ask13WhenFree());
            }

            if (Chapter == 7 && f == 72 && _gm.HasFlag("other_elias_evidence") &&
                !_gm.HasFlag("other_elias_choice") && !_asking72)
            {
                _asking72 = true;
                StartCoroutine(AskOtherElias());
            }

            if (Chapter == 10 && f == 47 && !_gm.HasFlag("final_decision") && !_askingFinal)
            {
                _askingFinal = true;
                StartCoroutine(AskFinalDecision());
            }
        }

        /// <summary>True when a modal choice may be presented right now.</summary>
        bool ReadyForChoice()
        {
            if (!_begun || _gm == null || _gm.State != GameState.Playing) return false;
            if (ChoiceUI.Visible) return false;
            var pv = PassengerVerification.Instance;
            if (pv != null && pv.EncounterActive) return false;
            return true;
        }

        IEnumerator Ask13WhenFree()
        {
            _asking13 = true;
            while (!ReadyForChoice()) yield return null;

            if (Chapter != 6 || CurrentFloor == 13 || _gm.HasFlag("visited_13") || _asked13)
            {
                _asking13 = false;
                yield break;
            }

            _asked13 = true;
            ChoiceUI.Show(
                "Dispatch: there is a floor between 33 and 39. It is not on your panel.",
                "डिस्पैच: 33 और 39 के बीच एक मंज़िल है। यह तुम्हारे पैनल पर नहीं है।",
                new[]
                {
                    CampaignText.Label("PRESS 13 — go down", "13 दबाओ — नीचे जाओ"),
                    CampaignText.Label("NOT YET", "अभी नहीं")
                },
                idx =>
                {
                    if (idx == 0)
                    {
                        ElevatorController.Instance?.RequestFloor(13);
                        CampaignText.Note("A button labelled 13 lights up between the floors.",
                            "13 लेबल वाला बटन मंज़िलों के बीच जल उठता है।", 4f);
                        LastLift.Audio.AudioDirector.Instance?.Play2D("button_beep", 0.7f, 0.7f);
                    }
                    else
                    {
                        _asked13 = false;
                        _retry13At = Time.unscaledTime + 25f;
                    }
                },
                "E-07 has carried twelve people tonight. One of them was never on the manifest.",
                "E-07 ने आज रात बारह लोगों को ढोया। उनमें से एक कभी सूची में नहीं था।");
            _asking13 = false;
        }

        IEnumerator AskOtherElias()
        {
            while (!ReadyForChoice()) yield return null;
            if (Chapter != 7 || _gm.HasFlag("other_elias_choice"))
            {
                _asking72 = false;
                yield break;
            }

            ChoiceUI.Show(
                "A man stands in the doorway of 7201. He says he is Elias Ward. He has your face.",
                "एक आदमी 7201 के दरवाज़े पर खड़ा है। वह कहता है कि वह एलियस वार्ड है। उसका चेहरा तुम्हारा है।",
                new[]
                {
                    CampaignText.Label("SHOW THE LAB ID — he is a reconstruction",
                        "लैब ID दिखाओ — वह एक पुनर्निर्माण है"),
                    CampaignText.Label("LET HIM IN — he is you", "उसे अंदर आने दो — वह तुम हो")
                },
                idx =>
                {
                    _gm.SetFlag("other_elias_choice");
                    if (idx == 0)
                    {
                        _gm.SetFlag("rejected_other_elias");
                        HorrorDirector.Instance?.Fire("id_card_mismatch");
                        HorrorDirector.Instance?.AddFear(18f);
                        CampaignText.Say(
                            "His face flickers for half a second — the delay of a reflection that learned too late.",
                            "उसका चेहरा आधा सेकंड के लिए टूटता है — देर से सीखे परावर्तन की देरी।");
                        LastLift.Audio.AudioDirector.Instance?.Play2D("static_burst", 0.7f);
                    }
                    else
                    {
                        _gm.SetFlag("accepted_other_elias");
                        HorrorDirector.Instance?.AddFear(25f);
                        LastLift.UI.HUD.Instance?.SetSubtitle(
                            LastLift.Core.Loc.GetSubtitle("sub.other_elias"));
                        LastLift.Audio.AudioDirector.Instance?.Play2D("whisper_low", 0.8f);
                    }
                },
                "Two files, one face, no pulse on either doorframe.",
                "दो फ़ाइलें, एक चेहरा, किसी भी दरवाज़े पर कोई धड़कन नहीं।");
            _asking72 = false;
        }

        IEnumerator AskFinalDecision()
        {
            while (!ReadyForChoice()) yield return null;
            if (Chapter != 10 || _gm.HasFlag("final_decision"))
            {
                _askingFinal = false;
                yield break;
            }

            var labels = new List<string>
            {
                CampaignText.Label("ESCAPE — evacuate the survivors",
                    "बचाव — बचे हुए लोगों को निकालो"),
                CampaignText.Label("REPLACE ELIAS — let it wear your face",
                    "एलियस की जगह लो — उसे तुम्हारा चेहरा पहनने दो"),
                CampaignText.Label("SACRIFICE — disable E-07 forever",
                    "बलिदान — E-07 को हमेशा के लिए बंद करो"),
                CampaignText.Label("ENDLESS SHIFT — bring yourself back up",
                    "अनंत शिफ़्ट — खुद को वापस ऊपर ले आओ")
            };
            if (EndingsManager.TruthEligible())
            {
                labels.Add(CampaignText.Label("THE TRUTH — release the twelve",
                    "सच — बारहों को मुक्त करो"));
            }

            bool truth = EndingsManager.TruthEligible();
            ChoiceUI.Show(
                "Sarah: Verify the remaining survivors. Then decide what comes down.",
                "सारा: बाकी बचे हुए लोगों की जाँच करो। फिर तय करो कि नीचे क्या आता है।",
                labels.ToArray(),
                idx =>
                {
                    _gm.SetFlag("final_decision");
                    int choice = truth && idx == labels.Count - 1 ? 4 : idx;
                    StartCoroutine(EndingsManager.Run(choice, this));
                },
                EndingsManager.TruthEligible()
                    ? "All twelve identities. The medical record. The confession. The separator. You know what you have to do."
                    : "The lift is holding. The storm is not waiting.",
                EndingsManager.TruthEligible()
                    ? "बारहों पहचान। मेडिकल रिकॉर्ड। स्वीकारोक्ति। सेपरेटर। तुम जानते हो क्या करना है।"
                    : "लिफ्ट रुकी है। तूफ़ान इंतज़ार नहीं कर रहा।");
            _askingFinal = false;
        }

        // ---------------------------------------------------------------- puzzle callbacks

        void OnPowerSolved()
        {
            _gm.SetFlag("power_restored");
            BoostCorridorLight(1.25f, new Color(0.86f, 0.88f, 0.80f));
            HorrorDirector.Instance?.AddFear(-5f);
        }

        void OnSensorsSolved()
        {
            _gm.SetFlag("sensors_repaired");
            ElevatorController.Instance?.SetPhantomWeight(0f);
            HorrorDirector.Instance?.AddFear(-5f);
        }

        void OnCh5Solved()
        {
            _gm.SetFlag("ch5_power");
            if (_chaseOn)
            {
                OccupantAI.Instance?.Deactivate();
                _chaseOn = false;
            }
            BoostCorridorLight(1.2f, new Color(0.84f, 0.87f, 0.78f));
            HorrorDirector.Instance?.AddFear(-8f);
            CampaignText.Say(
                "The lights come up. The corridor is empty — it was not empty a moment ago.",
                "लाइटें जल उठती हैं। कॉरिडोर खाली है — एक पल पहले खाली नहीं था।");
        }

        void OnPumpSolved()
        {
            _gm.SetFlag("drained");
            HorrorDirector.Instance?.AddFear(-6f);
            CampaignText.Note(
                "DRAINAGE RESTORED — Basement 4 is accessible below.",
                "ड्रेनेज बहाल — बेसमेंट 4 नीचे उपलब्ध है।", 5f);
        }

        // ---------------------------------------------------------------- beats

        void PowerRestoredBeat()
        {
            HorrorDirector.Instance?.Fire("reflection_desync");
            HorrorDirector.Instance?.AddFear(12f);
            LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.sarah_desync"));
            BoostCorridorLight(1.25f, new Color(0.86f, 0.88f, 0.80f));
            StartCoroutine(ClearSubtitleAfter(7f));
        }

        IEnumerator Intro()
        {
            _gm.SetFlag("prologue_intro");
            yield return new WaitForSeconds(2.5f);
            LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.sarah_hear"));
            yield return new WaitForSeconds(5.5f);
            LastLift.UI.HUD.Instance?.SetSubtitle(LastLift.Core.Loc.GetSubtitle("sub.sarah_not_alone"));
            yield return new WaitForSeconds(5.5f);
            LastLift.UI.HUD.Instance?.SetSubtitle("");
        }

        IEnumerator ClearSubtitleAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (!ChoiceUI.Visible) LastLift.UI.HUD.Instance?.SetSubtitle("");
        }

        void ActivateChase()
        {
            var ai = OccupantAI.Instance;
            if (ai == null) return;
            ai.Activate(new Vector3(0f, 0f, 9.6f));
            _chaseOn = true;
            HorrorDirector.Instance?.AddFear(20f);
            LastLift.Audio.AudioDirector.Instance?.PlayAt("metal_creak",
                new Vector3(0f, 1.6f, 9.6f), 0.9f);
            CampaignText.Note(
                "Something tall stepped out of the far dark. Finish the grid — quickly.",
                "दूर के अंधेरे से कुछ लंबा बाहर निकला। ग्रिड जल्दी खत्म करो।", 5f);
        }

        void BoostCorridorLight(float intensity, Color color)
        {
            var go = GameObject.Find("Light_Corridor");
            if (go == null) return;
            var l = go.GetComponent<Light>();
            if (l == null) return;
            l.intensity = intensity;
            l.color = color;
        }

        // ---------------------------------------------------------------- save sync

        /// <summary>
        /// After a continue the dressing, the lift and the saved floor must agree.
        /// The landing is a single shared shell, so a player saved inside it can
        /// simply ride back to their floor; anyone saved in the staged apartment
        /// just gets the dressing swapped.
        /// </summary>
        IEnumerator SyncSavedFloor()
        {
            yield return null;
            var d = _gm.Data;
            var lift = ElevatorController.Instance;
            if (lift == null || d.currentFloor == lift.CurrentFloor) yield break;

            var rig = PlayerRig.Instance;
            bool inLanding = rig != null &&
                             Mathf.Abs(rig.transform.position.x) < 4.5f &&
                             rig.transform.position.z > -0.6f &&
                             rig.transform.position.z < 11.5f;

            if (inLanding)
            {
                rig.Teleport(new Vector3(0f, 0.08f, -0.10f), 0f, 0f);
                yield return new WaitForSeconds(0.2f);
                lift.RequestFloor(d.currentFloor);
            }
            else
            {
                FloorBuilder.Instance?.Dress(d.currentFloor);
            }
        }

        // ---------------------------------------------------------------- endless loop

        /// <summary>
        /// Ending 4: wipe the run's story state, reset every puzzle and put Elias
        /// back in E-07 at 02:17 AM. Chapter-specific objects stay in the world
        /// (their spawn guards are session-local) while flags reset, so the whole
        /// campaign becomes playable again from the prologue.
        /// </summary>
        public void RestartLoop()
        {
            if (_gm == null) return;
            var d = _gm.Data;

            d.chapter = 0;
            d.currentFloor = 47;
            d.flags.Clear();
            d.evidence.Clear();
            d.notebook.Clear();
            d.acceptedPassengers.Clear();
            d.rejectedPassengers.Clear();
            d.collectedIdentities.Clear();
            d.endingUnlocked = "";
            d.checkpointId = "";
            d.playerX = 0f; d.playerY = 0.08f; d.playerZ = -0.10f;
            d.yaw = 0f; d.pitch = 0f;
            d.flashlightBattery = 1f;
            d.fear = 0f;

            foreach (var p in _puzzles) if (p != null) p.ResetPuzzle();
            foreach (var s in _shardComps) if (s != null) s.ResetShard();

            _hadPower = false;
            _enc1 = _enc2 = _enc3 = _enc4 = false;
            _asked13 = _asking13 = _asking72 = _askingFinal = false;
            _retry13At = 0f;
            _chaseOn = false;
            OccupantAI.Instance?.Deactivate();

            var lift = ElevatorController.Instance;
            if (lift != null)
            {
                lift.SetPhantomWeight(0f);
                lift.SetDoorsLocked(false);
                lift.SetMainLight(1f, new Color(0.92f, 0.95f, 0.88f));
                lift.SetEmergencyLight(0.15f);
                lift.VisiblePersons = 0;
                lift.ThermalSignals = 0;
                lift.Heartbeats = 0;
                lift.IdentityStatus = "UNKNOWN";
            }
            BoostCorridorLight(1.15f, new Color(0.85f, 0.87f, 0.80f));

            var rig = PlayerRig.Instance;
            if (rig != null)
            {
                rig.Teleport(new Vector3(0f, 0.08f, -0.10f), 0f, 0f);
                rig.Flashlight.AddBattery(100f - rig.Flashlight.Battery);
            }

            Chapter = 0;
            _lastFloor = CurrentFloor;
            OnFloor(_lastFloor);

            if (lift != null && lift.CurrentFloor != 47) lift.RequestFloor(47);
            else if (lift != null) lift.OpenDoors();

            LastLift.Audio.AudioDirector.Instance?.PlayMusic("mus_dread", 2f);
            Debug.Log("[Campaign] Endless Shift — run reset to chapter 0.");
        }
    }
}
