using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.BellsAndWhistles;

namespace LanguageSwitcher
{
    /// <summary>Remembers where the game drew Chinese text in the current frame, so the mouse can be matched to it.</summary>
    internal static class TextTracker
    {
        private static readonly List<(string Text, Rectangle Area)> Drawn = new();

        private static readonly List<Rectangle> Other = new();

        /// <summary>Where text without Chinese was drawn.</summary>
        public static IReadOnlyList<Rectangle> OtherText => Other;

        /// <summary>Patch the game's two ways of drawing text: MonoGame's sprite fonts and <see cref="SpriteText"/>.</summary>
        public static void Apply(Harmony harmony)
        {
            var spriteFontPostfix = new HarmonyMethod(typeof(TextTracker), nameof(AfterDrawString));
            foreach (var method in typeof(SpriteBatch).GetMethods())
            {
                if (method.Name == nameof(SpriteBatch.DrawString) && method.GetParameters()[1].ParameterType == typeof(string))
                    harmony.Patch(method, postfix: spriteFontPostfix);
            }

            var spriteTextPostfix = new HarmonyMethod(typeof(TextTracker), nameof(AfterSpriteText));
            foreach (var method in typeof(SpriteText).GetMethods())
            {
                if (method.Name == nameof(SpriteText.drawString))
                    harmony.Patch(method, postfix: spriteTextPostfix);
            }
        }

        public static void Clear()
        {
            Drawn.Clear();
            Other.Clear();
        }

        /// <summary>A copy of everything tracked so far, in drawing order.</summary>
        public static List<(string Text, Rectangle Area)> Snapshot() => new(Drawn);

        /// <summary>The topmost Chinese text under the point, if any.</summary>
        public static (string Text, Rectangle Area)? At(Point point)
        {
            for (int i = Drawn.Count - 1; i >= 0; i--)
            {
                if (Drawn[i].Area.Contains(point))
                    return Drawn[i];
            }
            return null;
        }

        public static bool HasHanzi(string? text) => text != null && text.Any(c => c is >= '\u4E00' and <= '\u9FFF');

        private static void AfterDrawString(object[] __args)
        {
            // every string overload starts with (font, text, position, color); scaled ones add (rotation, origin, scale, ..)
            if (!Game1.uiMode || __args[1] is not string text || string.IsNullOrWhiteSpace(text))
                return;

            var font = (SpriteFont)__args[0];
            var position = (Vector2)__args[2];
            Vector2 scale = __args.Length > 6
                ? __args[6] is float number ? new Vector2(number) : (Vector2)__args[6]
                : Vector2.One;
            Vector2 origin = __args.Length > 5 ? (Vector2)__args[5] : Vector2.Zero;

            Vector2 size = font.MeasureString(text) * scale;
            Vector2 corner = position - origin * scale;
            var area = new Rectangle((int)corner.X, (int)corner.Y, (int)size.X, (int)size.Y);
            if (HasHanzi(text))
                Drawn.Add((text, area));
            else
                Other.Add(area);
        }

        private static void AfterSpriteText(string s, int x, int y)
        {
            if (!Game1.uiMode || !HasHanzi(s))
                return;

            Drawn.Add((s, new Rectangle(x, y, SpriteText.getWidthOfString(s), SpriteText.getHeightOfString(s))));
        }
    }
}
