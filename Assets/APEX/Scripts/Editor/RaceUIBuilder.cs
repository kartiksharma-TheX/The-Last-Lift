#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using Apex.Mobile;
using Apex.UI;

namespace Apex.Editor
{
    /// <summary>Builds the race-scene UI in code: HUD, touch controls,
    /// mini-map, pause menu and results screen — all wired and working.</summary>
    public static class RaceUIBuilder
    {
        public static void Build()
        {
            var canvas = UiFactory.MkCanvas("RaceCanvas");

            // ---------- HUD ----------
            var hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(canvas.transform, false);
            UiFactory.Full(hudGo.transform, "Fill").gameObject.SetActive(false); // keep hierarchy tidy

            var speed = MkHudText(hudGo.transform, "Speed", "0", 150,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-360, 470), new Vector2(-60, 650));
            var gear = MkHudText(hudGo.transform, "Gear", "1", 72,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-200, 380), new Vector2(-60, 480));
            var pos = MkHudText(hudGo.transform, "Position", "P1", 84, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -140), new Vector2(300, -40));
            var lap = MkHudText(hudGo.transform, "Lap", "LAP 1/2", 54, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -120), new Vector2(200, -40));
            var time = MkHudText(hudGo.transform, "Time", "00:00.000", 48, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-250, -190), new Vector2(250, -120));
            var objective = MkHudText(hudGo.transform, "Objective", "", 34, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-450, -260), new Vector2(450, -195));
            var score = MkHudText(hudGo.transform, "Score", "0", 64, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-250, -350), new Vector2(250, -265));
            var countdown = MkHudText(hudGo.transform, "Countdown", "3", 320,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -200), new Vector2(300, 200));
            countdown.gameObject.SetActive(false);
            var wrongWay = MkHudText(hudGo.transform, "WrongWay", "WRONG WAY!", 90, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(-400, -70), new Vector2(400, 70));
            wrongWay.color = new Color(1f, 0.2f, 0.2f);
            wrongWay.gameObject.SetActive(false);

            var nitro = UiFactory.MkSlider(hudGo.transform, "NitroBar");
            UiFactory.Place(nitro.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-260, 60), new Vector2(260, 120));

            var mapBox = UiFactory.Box(hudGo.transform, "Minimap",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-360, -380), new Vector2(-40, -60));
            var minimap = mapBox.gameObject.AddComponent<MinimapView>();

            // Touch controls.
            var steerZone = UiFactory.Box(hudGo.transform, "SteerZone",
                new Vector2(0, 0), new Vector2(0.45f, 1), Vector2.zero, Vector2.zero);
            var zoneImg = steerZone.gameObject.AddComponent<Image>();
            zoneImg.color = new Color(1, 1, 1, 0.02f);
            steerZone.gameObject.AddComponent<TouchSteerZone>();
            MkTouch(hudGo.transform, "BtnLeft", "◀", TouchButton.Action.Left,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 250), new Vector2(240, 450));
            MkTouch(hudGo.transform, "BtnRight", "▶", TouchButton.Action.Right,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(260, 250), new Vector2(460, 450));
            MkTouch(hudGo.transform, "BtnBrake", "BRAKE", TouchButton.Action.Brake,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-460, 250), new Vector2(-260, 450));
            MkTouch(hudGo.transform, "BtnThrottle", "GAS", TouchButton.Action.Throttle,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-240, 250), new Vector2(-40, 450));
            MkTouch(hudGo.transform, "BtnHB", "HB", TouchButton.Action.Handbrake,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-240, 470), new Vector2(-40, 600));

            var nitroBtn = UiFactory.MkButton(hudGo.transform, "BtnNitro", "NITRO", null, 44);
            UiFactory.Place(nitroBtn.GetComponent<RectTransform>(),
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-240, -70), new Vector2(-40, 70));
            var camBtn = UiFactory.MkButton(hudGo.transform, "BtnCam", "CAM", null, 36);
            UiFactory.Place(camBtn.GetComponent<RectTransform>(),
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-200, -500), new Vector2(-40, -400));
            var pauseBtn = UiFactory.MkButton(hudGo.transform, "BtnPause", "II", null, 40);
            UiFactory.Place(pauseBtn.GetComponent<RectTransform>(),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -260), new Vector2(180, -160));

            var hud = hudGo.AddComponent<HUDController>();
            hud.Bind(speed, gear, nitro, pos, lap, time, objective, countdown,
                wrongWay.gameObject, score, minimap, nitroBtn, camBtn, pauseBtn);

            // ---------- PAUSE ----------
            var pausePanel = UiFactory.MkPanel(canvas.transform, "PauseMenu", UiFactory.Panel);
            var pauseCol = UiFactory.Box(pausePanel.transform, "Column",
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(240, 600), new Vector2(-240, -600));
            var pauseVert = UiFactory.MkVertical(pauseCol, "List", 18, 0);
            var pauseTitle = UiFactory.MkText(pauseVert.transform, "Title", "PAUSED", 96, UiFactory.TextWhite);
            UiFactory.FitHeight(pauseTitle.rectTransform, 180f);
            var resume = UiFactory.MkButton(pauseVert.transform, "Resume", "RESUME", null, 44);
            UiFactory.FitHeight(resume.GetComponent<RectTransform>(), 112f);
            var restart = UiFactory.MkButton(pauseVert.transform, "Restart", "RESTART", null, 44);
            UiFactory.FitHeight(restart.GetComponent<RectTransform>(), 112f);
            var quit = UiFactory.MkButton(pauseVert.transform, "Quit", "QUIT TO MENU", null, 44);
            UiFactory.FitHeight(quit.GetComponent<RectTransform>(), 112f);
            var pauseCtl = pausePanel.gameObject.AddComponent<PauseMenuController>();
            pauseCtl.Wire(pausePanel.gameObject, resume, restart, quit);

            // ---------- RESULTS ----------
            var resPanel = UiFactory.MkPanel(canvas.transform, "Results", UiFactory.Panel);
            var resCol = UiFactory.Box(resPanel.transform, "Column",
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(180, 480), new Vector2(-180, -480));
            var resVert = UiFactory.MkVertical(resCol, "List", 18, 0);
            var resTitle = UiFactory.MkText(resVert.transform, "Title", "FINISHED", 110, UiFactory.TextWhite);
            UiFactory.FitHeight(resTitle.rectTransform, 200f);
            var resLines = UiFactory.MkText(resVert.transform, "Lines", "", 44, UiFactory.TextWhite);
            UiFactory.FitHeight(resLines.rectTransform, 260f);
            var retry = UiFactory.MkButton(resVert.transform, "Retry", "RACE AGAIN", null, 44);
            UiFactory.FitHeight(retry.GetComponent<RectTransform>(), 112f);
            var toMenu = UiFactory.MkButton(resVert.transform, "ToMenu", "MAIN MENU", null, 44);
            UiFactory.FitHeight(toMenu.GetComponent<RectTransform>(), 112f);
            var toGarage = UiFactory.MkButton(resVert.transform, "ToGarage", "GARAGE", null, 44);
            UiFactory.FitHeight(toGarage.GetComponent<RectTransform>(), 112f);
            var resCtl = resPanel.gameObject.AddComponent<ResultsUIController>();
            resCtl.Wire(resPanel.gameObject, resTitle, resLines, retry, toMenu, toGarage);
        }

        private static Text MkHudText(Transform parent, string name, string content,
            int size, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            return MkHudText(parent, name, content, size, TextAnchor.MiddleCenter, aMin, aMax, oMin, oMax);
        }

        private static Text MkHudText(Transform parent, string name, string content,
            int size, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var t = UiFactory.MkText(parent, name, content, size, UiFactory.TextWhite, align);
            UiFactory.Place(t.rectTransform, aMin, aMax, oMin, oMax);
            // HUD labels must not eat touch input.
            t.raycastTarget = false;
            return t;
        }

        private static void MkTouch(Transform parent, string name, string label,
            TouchButton.Action action, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var box = UiFactory.Box(parent, name, aMin, aMax, oMin, oMax);
            var img = box.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.10f);
            var t = UiFactory.MkText(box, "Label", label, 40, new Color(1, 1, 1, 0.75f));
            t.raycastTarget = false;
            var tb = box.gameObject.AddComponent<TouchButton>();
            tb.ButtonAction = action;
        }
    }
}
#endif
