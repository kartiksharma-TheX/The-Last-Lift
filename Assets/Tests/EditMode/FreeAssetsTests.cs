using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Apex.UI;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Verifies the free-licensed asset pack (#19): every Resources file
    /// loads, clips are non-silent, license texts ship alongside, and the
    /// OFL font applies as the UI default (regular + bold).
    /// </summary>
    public class FreeAssetsTests
    {
        private static readonly string[] Sfx =
        {
            "countdown-tick", "countdown-go", "win-short", "win-long", "lose",
            "game-over", "checkpoint", "achievement", "level-up", "coin-gold",
            "click-soft", "click-hard", "confirm", "cancel", "error",
            "slide", "rain-loop",
            "car_crash-1", "car_crash-2", "car_horn-1", "car_start-1", "applause-1",
        };

        [Test]
        public void All_Sfx_Load_And_Are_Audible()
        {
            Assert.AreEqual(22, Sfx.Length, "pack size locked");
            foreach (string name in Sfx)
            {
                var clip = Resources.Load<AudioClip>("Audio/SFX/" + name);
                Assert.IsNotNull(clip, name + " loads");
                Assert.Greater(clip.length, 0f, name + " non-empty");
                Assert.Greater(clip.samples, 0, name + " has samples");
            }
        }

        [Test]
        public void License_Texts_Ship_With_Assets()
        {
            Assert.IsNotNull(Resources.Load<TextAsset>("Audio/SFX/LICENSE-CC0-afgs"), "afgs CC0");
            Assert.IsNotNull(Resources.Load<TextAsset>("Audio/SFX/LICENSE-npm-game-sound-effects"), "npm pack");
            var ofl = Resources.Load<TextAsset>("Fonts/OFL");
            Assert.IsNotNull(ofl, "font OFL");
            Assert.IsTrue(ofl.text.Contains("SIL OPEN FONT LICENSE"), "OFL text intact");
        }

        [Test]
        public void Fonts_Load()
        {
            Assert.IsNotNull(Resources.Load<Font>("Fonts/ChakraPetch-SemiBold"), "body");
            Assert.IsNotNull(Resources.Load<Font>("Fonts/ChakraPetch-Bold"), "titles");
        }

        [Test]
        public void MkText_Uses_Free_Font_By_Default()
        {
            var go = new GameObject("FontProbe");
            try
            {
                var t = UiFactory.MkText(go.transform, "T", "APEX", 40, Color.white);
                Assert.AreEqual("ChakraPetch-SemiBold", t.font.name, "body default");
                var b = UiFactory.MkText(go.transform, "B", "APEX", 40, Color.white,
                    TextAnchor.MiddleCenter, true);
                Assert.AreEqual("ChakraPetch-Bold", b.font.name, "bold titles");
                var btn = UiFactory.MkButton(go.transform, "Btn", "GO", null, 40);
                var label = btn.transform.Find("Label").GetComponent<Text>();
                Assert.AreEqual("ChakraPetch-Bold", label.font.name, "button labels bold");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
