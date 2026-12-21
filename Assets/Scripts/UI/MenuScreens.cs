// THE LAST LIFT — MenuScreens: the four missing title/pause screens —
// Settings, Extras (endings + identities gallery), Chapters (replay select)
// and Credits. Self-contained IMGUI overlay: no prefabs, no scene objects,
// input-locked while open. Routed from HUD.OnMenuChoice.

using System;
using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Campaign;
using LastLift.Player;

namespace LastLift.UI
{
    public static class MenuScreens
    {
        public enum Kind { Settings, Extras, Chapters, Credits }

        public static bool Visible => _root != null;

        static GameObject _root;
        static Kind _kind;
        static int _sel;
        static float _repeat;
        static List<Row> _rows = new List<Row>();
        static GUIStyle _stTitle, _stRow, _stRowDim, _stHint, _stBody;

        class Row
        {
            public string label;
            public Func<string> get;      // value text, null → label-only row
            public Action<bool> step;     // left/right adjust, null → no adjust
            public Action activate;       // Enter/E action, null → display only
            public Func<bool> dim;        // greyed out?
        }

        // ------------------------------------------------------------------ open

        public static void Open(Kind k)
        {
            Close();
            _kind = k;
            _sel = 0;
            _repeat = 0f;
            BuildRows();

            _root = new GameObject("MenuScreens_Overlay");
            _root.AddComponent<Runner>();
            LockInput(true);
        }

        public static void Close()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            LockInput(false);
        }

        static void LockInput(bool locked)
        {
            var rig = PlayerRig.Instance;
            if (rig != null && rig.Input != null) rig.Input.InputLocked = locked;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.enabled = !locked;
        }

        // ----------------------------------------------------------------- rows

        static void BuildRows()
        {
            _rows.Clear();
            switch (_kind)
            {
                case Kind.Settings:
                    _rows.Add(new Row
                    {
                        label = "Subtitles",
                        get = () => GameSettings.Subtitles.ToString(),
                        step = d => Cycle((int)GameSettings.Subtitles, d, 0, 3,
                            v => GameSettings.Subtitles = (SubtitleLanguage)v)
                    });
                    _rows.Add(new Row
                    {
                        label = "Look sensitivity",
                        get = () => GameSettings.LookSensitivity.ToString("0.00"),
                        step = d => GameSettings.LookSensitivity =
                            Mathf.Clamp(GameSettings.LookSensitivity + (d ? 1f : -1f) * 0.25f, 0.25f, 3f)
                    });
                    _rows.Add(new Row
                    {
                        label = "Field of view",
                        get = () => Mathf.RoundToInt(GameSettings.Fov).ToString() + "°",
                        step = d => GameSettings.Fov =
                            Mathf.Clamp(GameSettings.Fov + (d ? 1f : -1f) * 5f, 70f, 110f)
                    });
                    _rows.Add(new Row
                    {
                        label = "Head bob",
                        get = () => On(GameSettings.HeadBob),
                        step = d => GameSettings.HeadBob = !GameSettings.HeadBob
                    });
                    _rows.Add(new Row
                    {
                        label = "Reduce motion",
                        get = () => On(GameSettings.ReduceMotion),
                        step = d => GameSettings.ReduceMotion = !GameSettings.ReduceMotion
                    });
                    _rows.Add(new Row
                    {
                        label = "Screen shake",
                        get = () => Mathf.RoundToInt(GameSettings.ShakeStrength * 100f) + "%",
                        step = d => GameSettings.ShakeStrength =
                            Mathf.Clamp(Mathf.Round((GameSettings.ShakeStrength + (d ? 1f : -1f) * 0.15f) * 100f) / 100f, 0f, 1.5f)
                    });
                    _rows.Add(new Row
                    {
                        label = "Motion blur",
                        get = () => On(GameSettings.MotionBlur),
                        step = d => GameSettings.MotionBlur = !GameSettings.MotionBlur
                    });
                    _rows.Add(new Row
                    {
                        label = "Invert Y",
                        get = () => On(GameSettings.InvertY),
                        step = d => GameSettings.InvertY = !GameSettings.InvertY
                    });
                    _rows.Add(new Row
                    {
                        label = "Left-handed",
                        get = () => On(GameSettings.LeftHanded),
                        step = d => GameSettings.LeftHanded = !GameSettings.LeftHanded
                    });
                    _rows.Add(new Row
                    {
                        label = "HUD scale",
                        get = () => GameSettings.HudScale.ToString("0.0") + "×",
                        step = d => GameSettings.HudScale =
                            Mathf.Clamp(Mathf.Round((GameSettings.HudScale + (d ? 1f : -1f) * 0.1f) * 10f) / 10f, 0.7f, 1.4f)
                    });
                    _rows.Add(new Row
                    {
                        label = "Master volume",
                        get = () => Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%",
                        step = d => GameSettings.MasterVolume =
                            Mathf.Clamp(Mathf.Round((GameSettings.MasterVolume + (d ? 1f : -1f) * 0.1f) * 10f) / 10f, 0f, 1f)
                    });
                    _rows.Add(new Row
                    {
                        label = "Difficulty",
                        get = () => GameSettings.Difficulty.ToString(),
                        step = d => Cycle((int)GameSettings.Difficulty, d, 0, 4,
                            v => GameSettings.Difficulty = (Difficulty)v)
                    });
                    _rows.Add(new Row { label = "— applied instantly, saved automatically —" });
                    break;

                case Kind.Extras:
                {
                    int found = 0;
                    for (int i = 0; i < 5; i++)
                        if (PlayerPrefs.GetInt("ll.ending." + i, 0) == 1) found++;
                    string[] names =
                    {
                        "I · The Last Passenger",
                        "II · The Occupant Was You",
                        "III · Seven-Twenty Loop",
                        "IV · The Empty Chair",
                        "V · The Truth (locked until all evidence)"
                    };
                    _rows.Add(new Row { label = "ENDINGS  —  " + found + " of 5 unlocked" });
                    for (int i = 0; i < 5; i++)
                    {
                        bool got = PlayerPrefs.GetInt("ll.ending." + i, 0) == 1;
                        string n = names[i];
                        _rows.Add(new Row { label = (got ? "✓ " : "✗ ") + n + (got ? "" : "   (not found)") });
                    }
                    var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
                    int ids = d != null ? d.collectedIdentities.Count : 0;
                    _rows.Add(new Row { label = "IDENTITIES  —  " + ids + " of 12 recovered" });
                    int ch = GameManager.Instance != null ? GameManager.Instance.Chapter : 0;
                    _rows.Add(new Row { label = "PROGRESS  —  chapter " + ch + " of 10" });
                    break;
                }

                case Kind.Chapters:
                {
                    int ch = GameManager.Instance != null ? GameManager.Instance.Chapter : 0;
                    _rows.Add(new Row { label = "SELECT CHAPTER  —  unlocked up to " + ch });
                    string[] titles =
                    {
                        "Prologue — The Empty Car",
                        "Chapter 1 — The Birthday Floor",
                        "Chapter 2 — The Passenger Who Wasn't There",
                        "Chapter 3 — Six Minutes Ahead",
                        "Chapter 4 — The Name on the Chart",
                        "Chapter 5 — Floor 19",
                        "Chapter 6 — The Thirteenth Stop",
                        "Chapter 7 — The Other Operator",
                        "Chapter 8 — Something in the Cables",
                        "Chapter 9 — What Elias Did",
                        "Chapter 10 — The Last Lift"
                    };
                    for (int i = 0; i < titles.Length; i++)
                    {
                        int idx = i;
                        bool open = i <= ch;
                        _rows.Add(new Row
                        {
                            label = (open ? "" : "🔒 ") + titles[i],
                            dim = () => !open,
                            activate = () =>
                            {
                                if (!open) return;
                                CampaignDirector.Instance?.JumpToChapter(idx);
                                Close();
                            }
                        });
                    }
                    break;
                }

                case Kind.Credits:
                    foreach (var line in CreditsLines())
                        _rows.Add(new Row { label = line });
                    break;
            }

            _rows.Add(new Row
            {
                label = "BACK",
                activate = Close
            });
        }

        static string[] CreditsLines() => new[]
        {
            "THE LAST LIFT",
            "A psychological supernatural horror game",
            "",
            "Design · Code · Writing · Audio · Art",
            "  built entirely inside Unity 6 URP —",
            "  no store assets, no paid tools.",
            "",
            "FONT",
            "  Noto Sans Devanagari — SIL Open Font License",
            "",
            "PHOTOREAL PROPS (CC0 / open licenses)",
            "  Poly Haven scans via Un96/home-3d-models",
            "  Khronos glTF-Sample-Assets",
            "",
            "REFERENCE TEXTURES",
            "  three.js example textures (MIT repository)",
            "",
            "Everything else — procedural, generated, original.",
            "",
            "Thank you for riding E-07.",
        };

        // ---------------------------------------------------------------- input

        static void Tick()
        {
            if (_rows.Count == 0) return;

            float dt = Time.unscaledDeltaTime;
            _repeat -= dt;

            bool up = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            bool down = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
            bool holdUp = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool holdDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

            if (_repeat <= 0f)
            {
                if (holdUp && !up) { up = true; _repeat = 0.22f; }
                else if (holdDown && !down) { down = true; _repeat = 0.22f; }
                else if (!holdUp && !holdDown) _repeat = 0f;
            }

            if (up)
            {
                _sel = (_sel - 1 + _rows.Count) % _rows.Count;
                Bump();
            }
            if (down)
            {
                _sel = (_sel + 1) % _rows.Count;
                Bump();
            }

            var row = _rows[Mathf.Clamp(_sel, 0, _rows.Count - 1)];
            bool canStep = row.step != null && (row.dim == null || !row.dim());

            if (canStep && (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)))
            {
                row.step(false);
                AfterChange();
            }
            if (canStep && (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)))
            {
                row.step(true);
                AfterChange();
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
            {
                row.activate?.Invoke();
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace) ||
                Input.GetKeyDown(KeyCode.Q))
            {
                Close();
            }
        }

        static void AfterChange()
        {
            GameSettings.Apply();
            GameSettings.ApplyVolume();
            GameSettings.Save();
        }

        static void Bump()
        {
            // tiny tick would need audio; silence is fine for menus
        }

        static void Cycle(int cur, bool dir, int min, int max, Action<int> set)
        {
            int v = cur + (dir ? 1 : -1);
            if (v > max) v = min;
            if (v < min) v = max;
            set(v);
        }

        static string On(bool v) => v ? "ON" : "OFF";

        // ---------------------------------------------------------------- draw

        class Runner : MonoBehaviour
        {
            void Update() { Tick(); }

            void OnGUI()
            {
                EnsureStyles();
                var prevZ = GUI.depth;
                GUI.depth = -50;

                GUI.color = new Color(0f, 0f, 0f, 0.82f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;

                float w = Mathf.Min(760f, Screen.width - 40f);
                float rowH = Mathf.Min(34f, Screen.height / 18f);
                int visible = Mathf.Max(4, Mathf.FloorToInt((Screen.height - 170f) / rowH));
                float x = (Screen.width - w) * 0.5f;
                float y = 78f;

                GUI.Box(new Rect(x - 16f, y - 58f, w + 32f, visible * rowH + 130f), GUIContent.none);
                GUI.Label(new Rect(x, y - 50f, w, 40f), Title(), _stTitle);

                int first = Mathf.Max(0, Mathf.Min(_sel - visible / 2, _rows.Count - visible));
                for (int i = first; i < Mathf.Min(_rows.Count, first + visible); i++)
                {
                    var r = _rows[i];
                    bool sel = i == _sel;
                    bool dimmed = r.dim != null && r.dim();
                    var style = dimmed ? _stRowDim : sel ? _stRow : _stRow;
                    var rect = new Rect(x, y + (i - first) * rowH, w, rowH);

                    if (sel)
                    {
                        GUI.color = new Color(0.62f, 0.10f, 0.12f, 0.55f);
                        GUI.DrawTexture(rect, Texture2D.whiteTexture);
                        GUI.color = Color.white;
                    }

                    string text = r.label;
                    if (r.get != null) text += "   " + r.get();
                    if (r.step != null && !dimmed && sel) text += "    ◀  ▶";
                    GUI.Label(new Rect(rect.x + 14f, rect.y, rect.width - 20f, rect.height), text, style);
                }

                GUI.Label(new Rect(x, y + visible * rowH + 14f, w, 24f),
                    "W/S select · A/D adjust · ENTER confirm · ESC back", _stHint);

                GUI.depth = prevZ;
            }

            string Title()
            {
                switch (_kind)
                {
                    case Kind.Settings: return "S E T T I N G S";
                    case Kind.Extras: return "E X T R A S";
                    case Kind.Chapters: return "C H A P T E R S";
                    default: return "C R E D I T S";
                }
            }
        }

        static void EnsureStyles()
        {
            if (_stTitle != null) return;
            _stTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.036f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.93f, 0.91f, 0.86f) }
            };
            _stRow = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.024f),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.88f, 0.87f, 0.83f) }
            };
            _stRowDim = new GUIStyle(_stRow)
            {
                normal = { textColor = new Color(0.45f, 0.45f, 0.44f) }
            };
            _stHint = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.019f),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.55f, 0.54f, 0.52f) }
            };
            _stBody = new GUIStyle(_stRow);
        }
    }
}
