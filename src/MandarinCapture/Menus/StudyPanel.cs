using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace LanguageSwitcher
{
    /// <summary>Draws each word of a line as a card with Pinyin, Hanzi and English, with the game's English sentence underneath.</summary>
    /// <remarks>Tone marks are drawn by the panel itself, so they don't depend on which accented letters the game's fonts contain.</remarks>
    internal sealed class StudyPanel
    {
        private const int Padding = 28;
        private const int CardPadding = 8;
        private const int CardGap = 8;
        private const int RowGap = 10;
        private const int MarkSpace = 18; // room above the Pinyin letters for tone marks
        private const int GlossWidth = 140; // longer meanings wrap onto a second line
        private const float PinyinScale = 1f;
        private const float HanziScale = 1.25f;
        private const float GlossScale = 0.85f;
        private const float SentenceScale = 1f;

        private static readonly Color PinyinColor = new(40, 52, 110);
        private static readonly Color EnglishColor = new(30, 90, 40);

        // GetGlyphs copies the whole table on each call, so keep one copy per font
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SpriteFont, Dictionary<char, SpriteFont.Glyph>> GlyphCache = new();

        private readonly SpriteFont hanziFont;
        private readonly SpriteFont latinFont;

        public StudyPanel(SpriteFont hanziFont, SpriteFont latinFont)
        {
            this.hanziFont = hanziFont;
            this.latinFont = latinFont;
        }

        /// <summary>Draw the panel above <paramref name="anchorTop"/>, or below <paramref name="anchorBottom"/> if that side has more room.</summary>
        public void Draw(SpriteBatch b, IReadOnlyList<ChineseWord> words, string? sentence, int anchorTop, int? anchorBottom = null)
        {
            int width = Math.Min(1300, Game1.uiViewport.Width - 32);
            int above = anchorTop - 16;
            int below = anchorBottom is { } edge ? Game1.uiViewport.Height - edge - 16 : 0;
            int available = Math.Max(120, Math.Max(above, below));

            // shrink long lines until they fit above the dialogue box
            float zoom = 1f;
            while (zoom > 0.75f && this.Layout(null, words, sentence, 0, 0, width, zoom) > available)
                zoom -= 0.05f;

            int height = this.Layout(null, words, sentence, 0, 0, width, zoom);
            int x = (Game1.uiViewport.Width - width) / 2;
            int y = height > above && below > above
                ? anchorBottom!.Value + 8
                : Math.Max(8, anchorTop - height - 8);

            IClickableMenu.drawTextureBox(b, x, y, width, height, Color.White);
            this.Layout(b, words, sentence, x, y, width, zoom);
        }

        /// <summary>Draw every Chinese text on screen as a word list in a free area beside the menu, leaving the menu itself untouched.</summary>
        /// <remarks>Text is never shrunk to fit: long sentences wrap, and entries that don't fit on screen are left to hovering.</remarks>
        /// <returns>False if neither side has room, in which case hovering is the only way to look words up.</returns>
        public bool DrawWordList(SpriteBatch b, IReadOnlyList<(string Hanzi, string Pinyin, string English)> entries, IReadOnlyList<Rectangle> occupied, string? hovered)
        {
            const int margin = 56; // menu frames reach a little past their outermost control
            const int inset = 24;
            const int gap = 14;
            const float hanziScale = 1f;
            const float pinyinScale = 0.95f;
            const float englishScale = 0.9f;

            int screenWidth = Game1.uiViewport.Width;
            int maxHeight = Game1.uiViewport.Height - 16;

            // free width on each side of everything on screen
            int left = (occupied.Count > 0 ? occupied.Min(area => area.Left) : screenWidth) - margin;
            int right = screenWidth - (occupied.Count > 0 ? occupied.Max(area => area.Right) : 0) - margin;
            int width = Math.Min(480, Math.Max(left, right) - 8);
            if (width < 240)
                return false;
            int inner = width - inset * 2;

            int hanziLine = (int)(this.hanziFont.LineSpacing * hanziScale);
            int pinyinLine = (int)(this.latinFont.LineSpacing * pinyinScale) + MarkSpace / 2;
            int englishLine = (int)(this.latinFont.LineSpacing * englishScale);

            var blocks = new List<(string Source, List<string> Hanzi, List<string> Pinyin, List<string> English, int Height)>();
            int height = inset * 2;
            foreach ((string source, string pinyin, string english) in entries)
            {
                List<string> hanziLines = WrapAnywhere(this.hanziFont, Safe(this.hanziFont, source.Replace("\n", "")), inner / hanziScale, text => text);
                List<string> pinyinLines = WrapAnywhere(this.latinFont, pinyin, inner / pinyinScale, text => Safe(this.latinFont, StripMarks(text)));
                List<string> englishLines = WrapAnywhere(this.latinFont, Safe(this.latinFont, english), inner / englishScale, text => text);
                int block = hanziLines.Count * hanziLine + pinyinLines.Count * pinyinLine + englishLines.Count * englishLine + gap;
                if (height + block > maxHeight)
                    break;

                blocks.Add((source, hanziLines, pinyinLines, englishLines, block));
                height += block;
            }
            if (blocks.Count == 0)
                return false;

            int x = left >= right ? 8 : screenWidth - width - 8;
            IClickableMenu.drawTextureBox(b, x, 8, width, height, Color.White);

            int y = 8 + inset;
            foreach (var block in blocks)
            {
                if (block.Source == hovered)
                    b.Draw(Game1.staminaRect, new Rectangle(x + 12, y - 4, width - 24, block.Height - 6), Color.SaddleBrown * 0.18f);

                int lineY = y;
                foreach (string line in block.Hanzi)
                {
                    DrawText(b, this.hanziFont, line, new Vector2(x + inset, lineY), Game1.textColor, hanziScale);
                    lineY += hanziLine;
                }
                foreach (string line in block.Pinyin)
                {
                    this.DrawPinyin(b, line, new Vector2(x + inset, lineY + MarkSpace / 2), pinyinScale);
                    lineY += pinyinLine;
                }
                foreach (string line in block.English)
                {
                    DrawText(b, this.latinFont, line, new Vector2(x + inset, lineY), EnglishColor, englishScale);
                    lineY += englishLine;
                }
                y += block.Height;
            }
            return true;
        }

        /// <summary>Wrap at spaces, or inside a run of characters that has none, as Chinese does.</summary>
        /// <param name="drawn">Turns text into what is actually drawn, for measuring.</param>
        private static List<string> WrapAnywhere(SpriteFont font, string text, float maxWidth, Func<string, string> drawn)
        {
            var lines = new List<string>();
            var line = new StringBuilder();
            foreach (char c in text)
            {
                line.Append(c);
                if (line.Length == 1 || font.MeasureString(drawn(line.ToString())).X <= maxWidth)
                    continue;

                // break at the last space if the line has one, otherwise before this character
                string full = line.ToString();
                int space = full.LastIndexOf(' ');
                int cut = space > 0 ? space : full.Length - 1;
                lines.Add(full[..cut].TrimEnd());
                line.Clear().Append(full[cut..].TrimStart());
            }
            if (line.Length > 0)
                lines.Add(line.ToString());
            return lines;
        }

        /// <summary>Lay out the panel, drawing it if <paramref name="b"/> isn't null, and return its height.</summary>
        private int Layout(SpriteBatch? b, IReadOnlyList<ChineseWord> words, string? sentence, int left, int top, int width, float zoom)
        {
            float pinyinScale = PinyinScale * zoom;
            float hanziScale = HanziScale * zoom;
            float glossScale = GlossScale * zoom;
            int pinyinHeight = (int)(this.latinFont.LineSpacing * pinyinScale) + MarkSpace;
            int hanziHeight = (int)(this.hanziFont.LineSpacing * hanziScale);
            int glossLine = (int)(this.latinFont.LineSpacing * glossScale);
            int rowHeight = CardPadding * 2 + pinyinHeight + hanziHeight + glossLine * 2;
            int inner = width - Padding * 2;

            int y = top + Padding;

            // key: which colour is which part of a word
            float keyX = left + Padding;
            foreach ((string label, Color color) in new[] { ("Pinyin (sound)", PinyinColor), ("Hanzi (Chinese)", Game1.textColor), ("English (meaning)", EnglishColor) })
            {
                if (b != null)
                {
                    b.Draw(Game1.staminaRect, new Rectangle((int)keyX, y + (int)(glossLine / 2f) - 7, 14, 14), color);
                    DrawText(b, this.latinFont, label, new Vector2((int)keyX + 22, y), color, glossScale);
                }
                keyX += 22 + this.latinFont.MeasureString(label).X * glossScale + 28;
            }
            y += glossLine + RowGap;

            foreach (List<Card> row in this.ArrangeRows(words, inner, pinyinScale, hanziScale, glossScale))
            {
                float x = left + (width - RowWidth(row)) / 2f; // centre each row
                foreach (Card card in row)
                {
                    if (b != null)
                    {
                        float centre = x + card.Width / 2;
                        if (card.Word.Pinyin.Length > 0)
                        {
                            var box = new Rectangle((int)x, y, (int)card.Width, rowHeight);
                            DrawBorder(b, box, Color.SaddleBrown * 0.6f);
                            // divider between the Chinese word and its meaning
                            b.Draw(Game1.staminaRect, new Rectangle(box.X + 6, y + CardPadding + pinyinHeight + hanziHeight - 2, box.Width - 12, 2), Color.SaddleBrown * 0.35f);
                        }

                        float pinyinWidth = this.latinFont.MeasureString(card.Pinyin).X * pinyinScale;
                        this.DrawPinyin(b, card.Word.Pinyin, new Vector2((int)(centre - pinyinWidth / 2), y + CardPadding + MarkSpace), pinyinScale);
                        this.DrawCentred(b, this.hanziFont, card.Hanzi, centre, y + CardPadding + pinyinHeight, Game1.textColor, hanziScale);
                        for (int i = 0; i < card.Gloss.Count; i++)
                            this.DrawCentred(b, this.latinFont, card.Gloss[i], centre, y + CardPadding + pinyinHeight + hanziHeight + i * glossLine + 2, EnglishColor, glossScale);
                    }
                    x += card.Width + CardGap;
                }
                y += rowHeight + RowGap;
            }

            if (!string.IsNullOrWhiteSpace(sentence))
            {
                float scale = SentenceScale * zoom;
                if (b != null)
                    b.Draw(Game1.staminaRect, new Rectangle(left + Padding, y, inner, 3), Color.SaddleBrown * 0.35f);
                y += RowGap;

                foreach (string line in Wrap(this.latinFont, Safe(this.latinFont, "English: " + sentence), inner / scale))
                {
                    if (b != null)
                        this.DrawCentred(b, this.latinFont, line, left + width / 2f, y, EnglishColor, scale);
                    y += (int)(this.latinFont.LineSpacing * scale);
                }
            }

            return y + Padding - top;
        }

        /// <summary>Measure each word and fill rows from left to right. Punctuation never starts a row.</summary>
        private List<List<Card>> ArrangeRows(IReadOnlyList<ChineseWord> words, int maxWidth, float pinyinScale, float hanziScale, float glossScale)
        {
            var groups = new List<List<Card>>(); // a word followed by its punctuation
            foreach (ChineseWord word in words)
            {
                string pinyin = Safe(this.latinFont, StripMarks(word.Pinyin));
                string hanzi = Safe(this.hanziFont, word.Hanzi);
                List<string> gloss = Wrap(this.latinFont, Safe(this.latinFont, word.Gloss), GlossWidth).Take(2).ToList();

                float content = Math.Max(
                    this.hanziFont.MeasureString(hanzi).X * hanziScale,
                    Math.Max(
                        this.latinFont.MeasureString(pinyin).X * pinyinScale,
                        gloss.Select(line => this.latinFont.MeasureString(line).X * glossScale).DefaultIfEmpty(0).Max()));

                bool punctuation = word.Pinyin.Length == 0 && word.Hanzi.All(c => !char.IsLetterOrDigit(c));
                var card = new Card(word, pinyin, hanzi, gloss, content + (punctuation ? 0 : CardPadding * 2));

                if (punctuation && groups.Count > 0)
                    groups[^1].Add(card);
                else
                    groups.Add(new List<Card> { card });
            }

            var rows = new List<List<Card>> { new() };
            foreach (List<Card> group in groups)
            {
                if (rows[^1].Count > 0 && RowWidth(rows[^1].Concat(group)) > maxWidth)
                    rows.Add(new List<Card>());
                rows[^1].AddRange(group);
            }
            return rows;
        }

        private static void DrawBorder(SpriteBatch b, Rectangle box, Color color)
        {
            b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Y, box.Width, 2), color);
            b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), color);
            b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Y, 2, box.Height), color);
            b.Draw(Game1.staminaRect, new Rectangle(box.Right - 2, box.Y, 2, box.Height), color);
        }

        private static float RowWidth(IEnumerable<Card> row) => row.Sum(card => card.Width + CardGap) - CardGap;

        private void DrawCentred(SpriteBatch b, SpriteFont font, string text, float centre, int y, Color color, float scale) =>
            DrawText(b, font, text, new Vector2((int)(centre - font.MeasureString(text).X * scale / 2), y), color, scale);

        private void DrawPinyin(SpriteBatch b, string pinyin, Vector2 position, float scale)
        {
            string letters = Safe(this.latinFont, StripMarks(pinyin));
            DrawText(b, this.latinFont, letters, position, PinyinColor, scale);

            var glyphs = GlyphCache.GetValue(this.latinFont, font => font.GetGlyphs());
            int unit = Math.Max(2, (int)Math.Round(3 * scale));
            int index = -1; // position of the current base letter
            int stacked = 0; // marks already drawn above it

            foreach (char c in pinyin.Normalize(NormalizationForm.FormD))
            {
                if (!IsMark(c))
                {
                    index++;
                    stacked = 0;
                    continue;
                }

                char letter = letters[index];
                if (!glyphs.TryGetValue(letter, out SpriteFont.Glyph glyph))
                    continue;

                float before = this.latinFont.MeasureString(letters[..index]).X;
                float after = this.latinFont.MeasureString(letters[..(index + 1)]).X;
                int centre = (int)(position.X + (before + after) / 2 * scale);
                int bottom = (int)(position.Y + glyph.Cropping.Y * scale) - 1 - stacked * unit * 3;
                DrawMark(b, c, centre, bottom, unit);
                stacked++;
            }
        }

        /// <summary>Draw one combining mark out of small squares, centred horizontally, ending at <paramref name="bottom"/>.</summary>
        private static void DrawMark(SpriteBatch b, char mark, int centre, int bottom, int unit)
        {
            // each point is (column, row) in squares, row 0 being the top of a two-square-high mark
            (float X, int Y)[] points = mark switch
            {
                '\u0304' => new[] { (-1.5f, 1), (-0.5f, 1), (0.5f, 1) },                // first tone
                '\u0301' => new[] { (-1f, 1), (0f, 0) },                                // second tone
                '\u030C' => new[] { (-1.5f, 0), (-0.5f, 1), (0.5f, 0) },                // third tone
                '\u0300' => new[] { (-1f, 0), (0f, 1) },                                // fourth tone
                _ => new[] { (-1.5f, 1), (0.5f, 1) },                                   // dots of ü
            };

            foreach ((float column, int row) in points)
                b.Draw(Game1.staminaRect, new Rectangle(centre + (int)(column * unit), bottom - (2 - row) * unit, unit, unit), PinyinColor);
        }

        private static bool IsMark(char c) => c is >= '\u0300' and <= '\u036F';

        private static string StripMarks(string text) =>
            new string(text.Normalize(NormalizationForm.FormD).Where(c => !IsMark(c)).ToArray());

        /// <summary>Replace characters the font can't draw, which would otherwise throw.</summary>
        private static string Safe(SpriteFont font, string text) =>
            new string(text.Select(c => font.Characters.Contains(c) ? c : '?').ToArray());

        /// <summary>Text with the same soft drop shadow the game uses.</summary>
        private static void DrawText(SpriteBatch b, SpriteFont font, string text, Vector2 position, Color color, float scale)
        {
            b.DrawString(font, text, position + new Vector2(-1.5f, 1.5f), Game1.textShadowColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
            b.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        }

        private static IEnumerable<string> Wrap(SpriteFont font, string text, float maxWidth)
        {
            var line = new StringBuilder();
            foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && font.MeasureString(line + " " + word).X > maxWidth)
                {
                    yield return line.ToString();
                    line.Clear();
                }
                if (line.Length > 0)
                    line.Append(' ');
                line.Append(word);
            }
            if (line.Length > 0)
                yield return line.ToString();
        }

        /// <summary>A measured word, with the text the fonts can actually draw.</summary>
        private sealed record Card(ChineseWord Word, string Pinyin, string Hanzi, List<string> Gloss, float Width);
    }
}
