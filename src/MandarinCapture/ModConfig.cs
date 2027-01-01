using StardewModdingAPI.Utilities;

namespace LanguageSwitcher
{
    public class ModConfig
    {
        /// <summary>The key or key combination that toggles the game's language.</summary>
        /// <remarks>Defaults to K instead of the more obvious F12, since F12 is Steam's default screenshot hotkey.</remarks>
        public KeybindList HotKey { get; set; } = KeybindList.Parse("K");

        /// <summary>The non-English language to toggle to (a <see cref="StardewValley.LocalizedContentManager.LanguageCode"/> name, e.g. "zh"). The hotkey toggles between this and English.</summary>
        public string PreferredLanguage { get; set; } = "zh";

        /// <summary>Whether to show an on-screen message after switching languages.</summary>
        public bool ShowNotifications { get; set; } = true;

        /// <summary>How many seconds the switch notification stays on screen.</summary>
        public int NotificationDuration { get; set; } = 3;

        /// <summary>The key or key combination that opens the bilingual dialogue replay log.</summary>
        public KeybindList ReplayLogHotKey { get; set; } = KeybindList.Parse("L");

        /// <summary>The key that saves the latest NPC line to captured.csv for Anki.</summary>
        public KeybindList SaveHotKey { get; set; } = KeybindList.Parse("F8");

        /// <summary>Whether to show the Pinyin and English panel above NPC dialogue.</summary>
        public bool ShowStudyPanel { get; set; } = true;

        /// <summary>The key that shows or hides the Pinyin and English panel.</summary>
        public KeybindList StudyPanelHotKey { get; set; } = KeybindList.Parse("F9");

        /// <summary>Whether to show small Pinyin and English labels next to Chinese text in menus.</summary>
        public bool ShowLabels { get; set; } = true;

        /// <summary>The key that shows or hides those labels.</summary>
        public KeybindList LabelsHotKey { get; set; } = KeybindList.Parse("F10");

        /// <summary>Whether to write the dialogue-capture, translation-lookup and font diagnostics to the SMAPI log.</summary>
        /// <remarks>Off by default: these fire several times per conversation, which drowns out the rest of the log during normal play. Turn it on when investigating why a particular line wasn't captured or translated - that's the output the fixes for those bugs were diagnosed from. Errors and warnings are always logged regardless of this setting.</remarks>
        public bool VerboseLogging { get; set; } = false;
    }
}
