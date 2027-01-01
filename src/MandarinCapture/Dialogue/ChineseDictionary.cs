using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace LanguageSwitcher
{
    /// <summary>One word of a Chinese sentence. <paramref name="Pinyin"/> and <paramref name="Gloss"/> are empty for punctuation, names in Latin letters and unknown characters.</summary>
    internal sealed record ChineseWord(string Hanzi, string Pinyin, string Gloss);

    /// <summary>Splits Chinese text into words and looks up their Pinyin and English meaning in CC-CEDICT.</summary>
    /// <remarks>Has no game dependencies, so it can be tested on its own.</remarks>
    internal sealed class ChineseDictionary
    {
        private const int MaxWordLength = 8;
        private const int MaxGlossLength = 18;

        /// <summary>Very common words whose first dictionary entry is the wrong reading or an unhelpful definition.</summary>
        private static readonly Dictionary<string, (string Pinyin, string Gloss)> Overrides = new()
        {
            ["的"] = ("de", "'s"), ["了"] = ("le", "(done)"), ["着"] = ("zhe", "(-ing)"), ["得"] = ("de", "(so)"),
            ["地"] = ("de", "(-ly)"), ["过"] = ("guò", "(ever)"), ["吗"] = ("ma", "(question)"), ["呢"] = ("ne", "(and?)"),
            ["吧"] = ("ba", "(suggestion)"), ["啊"] = ("a", "ah"), ["们"] = ("men", "(plural)"), ["个"] = ("gè", "(counter)"),
            ["我"] = ("wǒ", "I, me"), ["你"] = ("nǐ", "you"), ["他"] = ("tā", "he"), ["她"] = ("tā", "she"),
            ["这"] = ("zhè", "this"), ["那"] = ("nà", "that"), ["是"] = ("shì", "is, am"), ["在"] = ("zài", "at, in"),
            ["有"] = ("yǒu", "have"), ["不"] = ("bù", "not"), ["很"] = ("hěn", "very"), ["也"] = ("yě", "also"),
            ["都"] = ("dōu", "all"), ["就"] = ("jiù", "then"), ["还"] = ("hái", "still"), ["和"] = ("hé", "and"),
            ["要"] = ("yào", "want"), ["会"] = ("huì", "will, can"), ["好"] = ("hǎo", "good"), ["一"] = ("yī", "one"),
            ["说"] = ("shuō", "say"), ["看"] = ("kàn", "look"), ["给"] = ("gěi", "give"), ["对"] = ("duì", "to, right"),
            ["最"] = ("zuì", "most"), ["东西"] = ("dōngxi", "thing"), ["喜欢"] = ("xǐhuan", "like"),
            ["行"] = ("xíng", "OK"), ["长"] = ("cháng", "long"), ["只"] = ("zhǐ", "only"), ["上"] = ("shàng", "on, up"),
        };

        private static readonly Regex EntryLine = new(@"^\S+ (\S+) \[([^\]]*)\] /(.*)/\s*$", RegexOptions.Compiled);
        private static readonly Regex Parentheses = new(@"\([^()]*\)", RegexOptions.Compiled);

        private readonly Dictionary<string, (string Pinyin, string Gloss, int Rank)> entries = new(140_000);

        /// <summary>Load the gzipped CC-CEDICT file.</summary>
        public static ChineseDictionary Load(string path)
        {
            using var reader = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress), Encoding.UTF8);
            var dictionary = new ChineseDictionary();
            while (reader.ReadLine() is { } line)
                dictionary.Add(line);
            return dictionary;
        }

        /// <summary>Add a proper name, with Pinyin built from its characters.</summary>
        public void AddName(string hanzi, string english)
        {
            if (hanzi.Length < 2 || hanzi.Length > MaxWordLength || hanzi.Any(c => c < 0x4E00 || c > 0x9FFF))
                return;

            string pinyin = string.Concat(hanzi.Select(c => this.entries.TryGetValue(c.ToString(), out var entry) ? entry.Pinyin.ToLowerInvariant() : ""));
            if (pinyin.Length > 0)
                pinyin = char.ToUpperInvariant(pinyin[0]) + pinyin[1..];
            this.entries[hanzi] = (pinyin, english, 0);
        }

        /// <summary>Split text into words, preferring as few and as long words as possible.</summary>
        public List<ChineseWord> Segment(string text)
        {
            // best[i] = cheapest way to split the first i characters: fewest words, then the longest ones
            var best = new (int Words, int Score, int Start)[text.Length + 1];
            for (int end = 1; end <= text.Length; end++)
            {
                best[end] = (int.MaxValue, 0, end - 1);
                for (int start = Math.Max(0, end - MaxWordLength); start < end; start++)
                {
                    int length = end - start;
                    if (length > 1 && !this.entries.ContainsKey(text[start..end]))
                        continue;

                    int words = best[start].Words + 1;
                    int score = best[start].Score + length * length;
                    if (words < best[end].Words || (words == best[end].Words && score > best[end].Score))
                        best[end] = (words, score, start);
                }
            }

            var pieces = new List<string>();
            for (int end = text.Length; end > 0; end = best[end].Start)
                pieces.Add(text[best[end].Start..end]);
            pieces.Reverse();

            var result = new List<ChineseWord>();
            var other = new StringBuilder(); // keeps Latin words and numbers in one piece
            void FlushOther()
            {
                if (other.Length > 0)
                    result.Add(new ChineseWord(other.ToString(), "", ""));
                other.Clear();
            }

            foreach (string piece in pieces)
            {
                if (Overrides.TryGetValue(piece, out var fixedEntry))
                {
                    FlushOther();
                    result.Add(new ChineseWord(piece, fixedEntry.Pinyin, fixedEntry.Gloss));
                }
                else if (this.entries.TryGetValue(piece, out var entry))
                {
                    FlushOther();
                    result.Add(new ChineseWord(piece, entry.Pinyin, entry.Gloss));
                }
                else if (piece.Length == 1 && piece[0] < 128 && char.IsLetterOrDigit(piece[0]))
                    other.Append(piece);
                else
                {
                    FlushOther();
                    if (!string.IsNullOrWhiteSpace(piece))
                        result.Add(new ChineseWord(piece, "", ""));
                }
            }
            FlushOther();
            return result;
        }

        /// <summary>Convert one numbered syllable like <c>hao3</c> or <c>nu:3</c> to <c>hǎo</c>, <c>nǚ</c>.</summary>
        public static string ToToneMarks(string syllable)
        {
            syllable = syllable.Replace("u:", "ü").Replace("U:", "Ü");
            if (syllable.Length < 2 || !char.IsDigit(syllable[^1]))
                return syllable;

            int tone = syllable[^1] - '0';
            string letters = syllable[..^1];
            if (tone is < 1 or > 4)
                return letters;

            // the mark goes on a or e, on the o of "ou", otherwise on the last vowel
            int index = letters.IndexOfAny(new[] { 'a', 'e', 'A', 'E' });
            if (index < 0)
                index = letters.IndexOf("ou", StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                index = letters.LastIndexOfAny("iouüIOUÜ".ToCharArray());
            if (index < 0)
                return letters;

            char mark = "\u0304\u0301\u030C\u0300"[tone - 1];
            return (letters[..(index + 1)] + mark + letters[(index + 1)..]).Normalize(NormalizationForm.FormC);
        }

        private void Add(string line)
        {
            if (line.StartsWith('#'))
                return;
            Match match = EntryLine.Match(line);
            if (!match.Success)
                return;

            string word = match.Groups[1].Value;
            string numbered = match.Groups[2].Value;
            string[] definitions = match.Groups[3].Value.Split('/');

            // lower is better: surnames, proper nouns and cross-references lose to ordinary words
            string first = definitions[0];
            int rank = 0;
            if (first.StartsWith("surname ", StringComparison.Ordinal) || first.Contains("variant of"))
                rank = 3;
            else if (first.StartsWith("see ", StringComparison.Ordinal) || first.StartsWith("used in ", StringComparison.Ordinal))
                rank = 2;
            else if (numbered.Length > 0 && char.IsUpper(numbered[0]))
                rank = 1;

            if (this.entries.TryGetValue(word, out var existing) && existing.Rank <= rank)
                return;

            string pinyin = string.Join("", numbered.Split(' ').Select(ToToneMarks));
            this.entries[word] = (pinyin, ShortGloss(definitions), rank);
        }

        private static string ShortGloss(string[] definitions)
        {
            foreach (string definition in definitions)
            {
                if (definition.StartsWith("CL:", StringComparison.Ordinal))
                    continue;

                string gloss = Parentheses.Replace(definition, "").Split(';', ',')[0].Trim();
                if (gloss.StartsWith("to ", StringComparison.Ordinal))
                    gloss = gloss[3..];
                if (gloss.Length == 0)
                    continue;

                return gloss.Length <= MaxGlossLength ? gloss : gloss[..(MaxGlossLength - 2)].TrimEnd() + "..";
            }
            return "";
        }
    }
}
