using System;
using System.Text.RegularExpressions;
using DungeonMerchant.Core;
using UnityEngine;

namespace DungeonMerchant.UI
{
    /// <summary>
    /// Text of the in-game guide (story and how-to-play pages) and of the first-time hints.
    /// Lives in Resources/GameGuide. Text may contain TextMeshPro rich text and key tokens such as
    /// {Interact} or {UI/Inventory}, replaced with the player's current binding when shown.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Merchant/Guide/Guide Content")]
    public sealed class GameGuideContent : ScriptableObject
    {
        [Serializable]
        public sealed class Page
        {
            public string tab;
            public string title;
            [TextArea(8, 40)] public string body;
        }

        [Serializable]
        public sealed class Hint
        {
            [Tooltip("Id passed to FirstTimeHints.Show, e.g. stele-forge or scene-Level01_Crypt.")]
            public string id;
            public string title;
            [TextArea(3, 10)] public string body;
        }

        public Page[] pages = Array.Empty<Page>();
        public Hint[] hints = Array.Empty<Hint>();

        public Hint FindHint(string id) => Array.Find(hints, h => h != null && h.id == id);

        private static GameGuideContent cached;
        public static GameGuideContent Load()
        {
            if (cached == null) cached = Resources.Load<GameGuideContent>("GameGuide");
            return cached;
        }

        private static readonly Regex Token = new Regex(@"\{([A-Za-z][A-Za-z0-9]*(?:/[A-Za-z][A-Za-z0-9]*)?)\}");

        /// <summary>Replaces {Action} (Gameplay map) and {UI/Action} tokens with the current key names.</summary>
        public static string ResolveKeys(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return Token.Replace(text, match =>
            {
                string name = match.Groups[1].Value;
                string path = name.Contains("/") ? name : "Gameplay/" + name;
                try { return "<b>" + Friendly(GameInputService.Label(path)) + "</b>"; }
                catch (Exception) { return match.Value; } // Unknown action: leave the token visible.
            });
        }

        private static string Friendly(string label)
        {
            switch (label)
            {
                case "LMB": case "Left Button": return "Chuột trái";
                case "RMB": case "Right Button": return "Chuột phải";
                case "MMB": case "Middle Button": return "Chuột giữa";
                case "Left Control": case "Right Control": case "Control": return "Ctrl";
                case "Left Shift": case "Right Shift": case "Shift": return "Shift";
                case "Left Alt": case "Right Alt": case "Alt": return "Alt";
                case "Space": return "Space";
                case "Scroll/Y": case "Scroll Y": return "Lăn chuột";
                default:
                    if (string.IsNullOrEmpty(label)) return "?";
                    if (label.StartsWith("Digit") && label.Length > 5) return label.Substring(5);
                    return label.ToUpperInvariant();
            }
        }
    }
}
