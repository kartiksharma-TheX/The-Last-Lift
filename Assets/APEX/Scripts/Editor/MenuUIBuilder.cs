#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using Apex.UI;

namespace Apex.Editor
{
    /// <summary>Builds the entire menu-scene UI in code: main, career,
    /// settings and credits screens, all wired to working controllers.</summary>
    public static class MenuUIBuilder
    {
        public static void BuildMenuScene(UIManager ui, MainMenuController menu)
        {
            var canvas = UiFactory.MkCanvas("MenuCanvas");

            // ---------- MAIN ----------
            var main = UiFactory.MkPanel(canvas.transform, "Screen_Main", UiFactory.PanelSolid);
            var col = UiFactory.Box(main.transform, "Column",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(140, 120), new Vector2(-140, -100));
            var vert = UiFactory.MkVertical(col, "List", 16, 0);
            var title = UiFactory.MkText(vert.transform, "Title", "APEX\nWORLD TOUR", 120, UiFactory.TextWhite);
            UiFactory.FitHeight(title.rectTransform, 320f);
            var profile = UiFactory.MkText(vert.transform, "Profile", "Racer  •  Lv 1", 34, UiFactory.TextDim);
            UiFactory.FitHeight(profile.rectTransform, 56f);
            var credits = UiFactory.MkText(vert.transform, "Credits", "15,000 CR", 34, new Color(1f, 0.85f, 0.3f));
            UiFactory.FitHeight(credits.rectTransform, 56f);
            var career = MkMenuButton(vert.transform, "Career", "CAREER");
            var quick = MkMenuButton(vert.transform, "QuickRace", "QUICK RACE");
            var garage = MkMenuButton(vert.transform, "Garage", "GARAGE");
            var daily = MkMenuButton(vert.transform, "Daily", "DAILY CHALLENGE");
            var settings = MkMenuButton(vert.transform, "Settings", "SETTINGS");
            var creditsBtn = MkMenuButton(vert.transform, "CreditsBtn", "CREDITS");
            var quit = MkMenuButton(vert.transform, "Quit", "QUIT");
            var version = UiFactory.MkText(vert.transform, "Version", "APEX: WORLD TOUR", 28, UiFactory.TextDim);
            UiFactory.FitHeight(version.rectTransform, 48f);
            menu.Bind(career, quick, garage, daily, settings, creditsBtn, quit, profile, credits, version);
            ui.RegisterScreen("Main", main.gameObject);

            // ---------- CAREER ----------
            var careerScr = UiFactory.MkPanel(canvas.transform, "Screen_Career", UiFactory.PanelSolid);
            var careerTitle = UiFactory.MkText(careerScr.transform, "Title", "CAREER", 72, UiFactory.TextWhite);
            UiFactory.Place(careerTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -190), new Vector2(0, -40));
            var careerListBox = UiFactory.Box(careerScr.transform, "List",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(90, 200), new Vector2(-90, -210));
            var careerList = UiFactory.MkVertical(careerListBox, "Events", 14, 0);
            var careerBack = UiFactory.MkButton(careerScr.transform, "Back", "BACK", null, 40);
            UiFactory.Place(careerBack.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(300, 50), new Vector2(-300, 160));
            var careerCtl = careerScr.gameObject.AddComponent<CareerUIController>();
            careerCtl.Wire(careerList.transform, careerBack, careerTitle);
            ui.RegisterScreen("Career", careerScr.gameObject);

            // ---------- SETTINGS ----------
            var setScr = UiFactory.MkPanel(canvas.transform, "Screen_Settings", UiFactory.PanelSolid);
            var setTitle = UiFactory.MkText(setScr.transform, "Title", "SETTINGS", 72, UiFactory.TextWhite);
            UiFactory.Place(setTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -190), new Vector2(0, -40));
            var setListBox = UiFactory.Box(setScr.transform, "List",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(90, 200), new Vector2(-90, -210));
            var setList = UiFactory.MkVertical(setListBox, "Rows", 14, 0);
            var setBack = UiFactory.MkButton(setScr.transform, "Back", "BACK", null, 40);
            UiFactory.Place(setBack.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(300, 50), new Vector2(-300, 160));
            var setCtl = setScr.gameObject.AddComponent<SettingsUIController>();
            setCtl.Wire(setList.transform, setBack);
            ui.RegisterScreen("Settings", setScr.gameObject);

            // ---------- CREDITS ----------
            var credScr = UiFactory.MkPanel(canvas.transform, "Screen_Credits", UiFactory.PanelSolid);
            var credText = UiFactory.MkText(credScr.transform, "Body",
                "APEX: WORLD TOUR\n\nAn original arcade racing game.\nCode, design, data, vehicle bodies,\ntrack and synth audio by the APEX team.\n\nThird-party (free licenses):\nChakra Petch font (OFL, Google Fonts),\nSFX (CC0, loocnguyn),\ncar/crowd SFX (CC0, OGA via npm),\nsee ASSET_MANIFEST.md.\n\nBuilt with Unity 6 + URP.",
                40, UiFactory.TextWhite);
            UiFactory.Place(credText.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(60, 200), new Vector2(-60, -60));
            var credBack = UiFactory.MkButton(credScr.transform, "Back", "BACK", null, 40);
            UiFactory.Place(credBack.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(300, 50), new Vector2(-300, 160));
            var credCtl = credScr.gameObject.AddComponent<CreditsUIController>();
            credCtl.Wire(credBack);
            ui.RegisterScreen("Credits", credScr.gameObject);

            ui.Show("Main", false);
        }

        private static Button MkMenuButton(Transform parent, string name, string label)
        {
            var btn = UiFactory.MkButton(parent, name, label, null, 44);
            UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 112f);
            return btn;
        }
    }
}
#endif
