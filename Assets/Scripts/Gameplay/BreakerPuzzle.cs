using System;
using UnityEngine;
using LastLift.Core;
using LastLift.Player;

namespace LastLift.Gameplay
{
    /// <summary>
    /// Breaker / pump / sensor panel puzzle. Each toggle is its own interactable
    /// and must be thrown in left-to-right order; a wrong toggle resets the row
    /// with a buzz. Used for the prologue power restore, the Chapter 2 sensor
    /// repair, the Chapter 5 chase power and the Chapter 8 drainage pump.
    /// </summary>
    public class BreakerPuzzle : MonoBehaviour
    {
        public string PuzzleId = "puzzle";
        public int BreakerCount = 5;
        public string TitleEn = "BREAKER PANEL";
        public string TitleHi = "ब्रेकर पैनल";
        public Action OnSolved;

        public bool Solved { get; private set; }

        int _next;
        Renderer[] _toggles;
        Color _offColor = new Color(0.55f, 0.14f, 0.10f);
        Color _onColor = new Color(0.24f, 0.78f, 0.36f);

        public static BreakerPuzzle Spawn(Transform parent, Vector3 worldPos, float rotY,
                                          string id, int breakers, string en, string hi,
                                          Action onSolved)
        {
            var go = new GameObject("puzzle_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var puzzle = go.AddComponent<BreakerPuzzle>();
            puzzle.PuzzleId = id;
            puzzle.BreakerCount = breakers;
            puzzle.TitleEn = en;
            puzzle.TitleHi = hi;
            puzzle.OnSolved = onSolved;

            // steel back plate — photographic brushed-steel scan when available
            var body = MeshKit.Spawn("body", MeshKit.Box(new Vector3(0.62f, 0.74f, 0.06f)),
                PhotoKit.Surface("brushed_steel", new Color(0.48f, 0.50f, 0.52f), 0.55f, 0.75f,
                    new Vector2(1.5f, 1.5f), "panel_steel"),
                go.transform, Vector3.zero, default, false);
            var bc = body.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.62f, 0.74f, 0.10f);

            // label strip
            MeshKit.Spawn("label", MeshKit.Box(new Vector3(0.54f, 0.10f, 0.02f)),
                MaterialKit.Flat("pnl_" + id, new Color(0.06f, 0.07f, 0.08f)),
                go.transform, new Vector3(0f, 0.28f, 0.045f), default, false);

            puzzle._toggles = new Renderer[breakers];
            for (int i = 0; i < breakers; i++)
            {
                float x = -0.24f + (i * 0.48f / Mathf.Max(1, breakers - 1));
                var sw = MeshKit.Spawn("sw_" + i, MeshKit.Box(new Vector3(0.062f, 0.16f, 0.05f)),
                    MaterialKit.Flat("brk_" + id + "_" + i, puzzle._offColor, 0.35f, 0.1f),
                    go.transform, new Vector3(x, 0.02f, 0.05f), default, false);
                puzzle._toggles[i] = sw.GetComponent<Renderer>();

                var chip = sw.AddComponent<BoxCollider>();
                chip.size = new Vector3(0.085f, 0.20f, 0.09f);

                var comp = sw.AddComponent<BreakerSwitch>();
                comp.Owner = puzzle;
                comp.Index = i;
            }

            // small indicator lamp
            MeshKit.Spawn("lamp", MeshKit.Box(new Vector3(0.05f, 0.05f, 0.02f)),
                MaterialKit.Emissive("lamp_" + id, new Color(0.85f, 0.55f, 0.15f)),
                go.transform, new Vector3(0.24f, 0.28f, 0.05f), default, false);

            return puzzle;
        }

        public void Press(int index)
        {
            if (Solved) return;

            if (index == _next)
            {
                SetColor(index, _onColor);
                _next++;
                LastLift.Audio.AudioDirector.Instance?.Play2D("click_heavy", 0.55f,
                    0.95f + 0.05f * index);

                Campaign.CampaignText.Note(
                    TitleEn + "  " + _next + "/" + BreakerCount,
                    TitleHi + "  " + _next + "/" + BreakerCount, 2f);

                if (_next >= BreakerCount) Solve();
            }
            else
            {
                ResetPuzzle();
                LastLift.Audio.AudioDirector.Instance?.Play2D("buzz", 0.6f);
                Campaign.CampaignText.Note("Wrong order — the panel resets.",
                    "गलत क्रम — पैनल रीसेट हो गया।", 2.5f);
            }
        }

        void Solve()
        {
            Solved = true;
            LastLift.Audio.AudioDirector.Instance?.Play2D("sensor_alert", 0.7f);
            Campaign.CampaignText.Note(TitleEn + " — RESTORED.",
                TitleHi + " — बहाल हुआ।", 3.5f);
            OnSolved?.Invoke();
        }

        /// <summary>Used by the Endless Shift loop to make panels playable again.</summary>
        public void ResetPuzzle()
        {
            Solved = false;
            _next = 0;
            for (int i = 0; i < BreakerCount; i++) SetColor(i, _offColor);
        }

        void SetColor(int i, Color c)
        {
            if (_toggles == null || i < 0 || i >= _toggles.Length) return;
            var r = _toggles[i];
            if (r == null) return;
            var m = r.material; // instance created by the renderer on first access
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
        }
    }

    /// <summary>One physical toggle on a BreakerPuzzle.</summary>
    public class BreakerSwitch : MonoBehaviour, IInteractable
    {
        public BreakerPuzzle Owner;
        public int Index;

        public string PromptKey => "prompt.button";
        public bool CanInteract => Owner != null && !Owner.Solved;

        public void OnInteract(PlayerRig rig)
        {
            Owner?.Press(Index);
        }
    }
}
