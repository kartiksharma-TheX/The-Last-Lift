#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using Apex.UI;

namespace Apex.Editor
{
    /// <summary>Builds the garage-scene UI in code: car browser, stats,
    /// upgrade shop, paint picker — all wired to GarageUIController.</summary>
    public static class GarageUIBuilder
    {
        public static void Build()
        {
            var canvas = UiFactory.MkCanvas("GarageCanvas");

            var name = UiFactory.MkText(canvas.transform, "CarName", "", 54, UiFactory.TextWhite);
            UiFactory.Place(name.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(40, -200), new Vector2(-40, -40));
            var stats = UiFactory.MkText(canvas.transform, "CarStats", "", 32, UiFactory.TextDim);
            UiFactory.Place(stats.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(40, -270), new Vector2(-40, -200));
            var credits = UiFactory.MkText(canvas.transform, "Credits", "", 40, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(credits.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(40, -340), new Vector2(-40, -270));

            // Upgrade shop (left) + paints (right); car shows center-stage.
            var upBox = UiFactory.Box(canvas.transform, "Upgrades",
                new Vector2(0, 0), new Vector2(0.42f, 1),
                new Vector2(20, 420), new Vector2(-10, -360));
            var upList = UiFactory.MkVertical(upBox, "Rows", 10, 0);
            var paintBox = UiFactory.Box(canvas.transform, "Paints",
                new Vector2(0.58f, 0), new Vector2(1, 1),
                new Vector2(10, 420), new Vector2(-20, -360));
            var paintList = UiFactory.MkVertical(paintBox, "Rows", 10, 0);

            // Bottom control bar.
            var bar = UiFactory.Box(canvas.transform, "Bar",
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(20, 40), new Vector2(-20, 380));
            var prev = UiFactory.MkButton(bar, "Prev", "◀", null, 60);
            UiFactory.Place(prev.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(0, -85), new Vector2(150, 85));
            var next = UiFactory.MkButton(bar, "Next", "▶", null, 60);
            UiFactory.Place(next.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(160, -85), new Vector2(310, 85));
            var action = UiFactory.MkButton(bar, "Action", "SELECT", null, 40);
            UiFactory.Place(action.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(330, 175), new Vector2(-330, 335));
            var play = UiFactory.MkButton(bar, "Race", "RACE", null, 44);
            UiFactory.Place(play.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(330, 0), new Vector2(-330, 160));
            var back = UiFactory.MkButton(bar, "Back", "BACK", null, 40);
            UiFactory.Place(back.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-310, -85), new Vector2(0, 85));

            var ctl = canvas.gameObject.AddComponent<GarageUIController>();
            ctl.Wire(name, stats, credits, prev, next, action, play, back,
                upList.transform, paintList.transform);
        }
    }
}
#endif
