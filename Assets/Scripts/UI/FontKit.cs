using UnityEngine;

namespace LastLift.UI
{
    /// <summary>
    /// Font resolution. If a Devanagari-capable TTF is present in
    /// Resources/Fonts/NotoSansDevanagari.ttf it is used for everything;
    /// otherwise Unity's built-in legacy font is used and Hindi will render
    /// as tofu boxes. See README "Devanagari font" for the one-file drop-in.
    /// </summary>
    public static class FontKit
    {
        static Font _cached;
        static bool _looked;

        public static Font Get()
        {
            if (_looked) return _cached;
            _looked = true;

            _cached = Resources.Load<Font>("Fonts/NotoSansDevanagari");
            if (_cached == null) _cached = Resources.Load<Font>("Fonts/NotoSansDevanagari-Regular");

            if (_cached == null)
            {
                _cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_cached == null) _cached = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            if (_cached == null) Debug.LogWarning("[Font] no font resolved — UI text will be invisible.");
            return _cached;
        }
    }
}
