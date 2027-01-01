using System.IO;
using System.Text;
using StardewValley;

namespace LanguageSwitcher
{
    /// <summary>Appends a captured dialogue line to a CSV file that Anki can import: Chinese, other language, speaker, Pinyin.</summary>
    internal static class AnkiExporter
    {
        /// <summary>Append the entry to the file.</summary>
        /// <returns>False if the same card is already in the file.</returns>
        public static bool TryAppend(string path, DialogueLogEntry entry, string pinyin)
        {
            bool translationIsChinese = entry.TranslatedLanguage == LocalizedContentManager.LanguageCode.zh
                && entry.Language != LocalizedContentManager.LanguageCode.zh;
            string front = translationIsChinese ? entry.TranslatedText ?? "" : entry.Text;
            string back = translationIsChinese ? entry.Text : entry.TranslatedText ?? "";

            string row = $"{Quote(front)},{Quote(back)},{Quote(entry.Speaker)},{Quote(pinyin)}";
            if (File.Exists(path) && File.ReadAllText(path).Contains(row))
                return false;

            // the BOM is only written for a new file, so Excel reads Hanzi correctly
            File.AppendAllText(path, row + "\n", new UTF8Encoding(true));
            return true;
        }

        private static string Quote(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
