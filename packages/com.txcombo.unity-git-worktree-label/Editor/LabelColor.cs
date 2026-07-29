using System;
using UnityEngine;

namespace GitWorktreeLabel
{
    internal static class LabelColor
    {
        public static Color Resolve(string colorHex, string seed)
        {
            if (!string.IsNullOrEmpty(colorHex) && TryParseHex(colorHex, out var parsed))
            {
                return parsed;
            }

            return FromHashSeed(seed);
        }

        public static Color ForegroundFor(Color background)
        {
            var luminance = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return luminance > 0.55f ? Color.black : Color.white;
        }

        private static bool TryParseHex(string hex, out Color color)
        {
            var trimmed = hex.Trim();
            if (!trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                trimmed = "#" + trimmed;
            }

            return ColorUtility.TryParseHtmlString(trimmed, out color);
        }

        private static Color FromHashSeed(string seed)
        {
            var hash = StableHash(seed ?? string.Empty);

            // Fixed S/V range keeps the color readable on both light and dark editor skins.
            var hue = (hash % 360) / 360f;
            const float saturation = 0.55f;
            const float value = 0.85f;

            // Color.HSVToRGB starts from Color.clear internally and only ever overwrites
            // r/g/b, so the returned alpha is always 0 — force it to opaque explicitly.
            var color = Color.HSVToRGB(hue, saturation, value);
            color.a = 1f;
            return color;
        }

        private static uint StableHash(string value)
        {
            unchecked
            {
                const uint fnvOffset = 2166136261;
                const uint fnvPrime = 16777619;
                var hash = fnvOffset;
                foreach (var c in value)
                {
                    hash ^= c;
                    hash *= fnvPrime;
                }

                return hash;
            }
        }
    }
}
