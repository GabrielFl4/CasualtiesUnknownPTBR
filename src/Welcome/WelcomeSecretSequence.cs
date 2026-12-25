using System.Globalization;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Reabrir a janela mantém a próxima fala do protogen. Fechar o jogo reinicia a sequência.
    /// </summary>
    internal static class WelcomeSecretSequence
    {
        private static readonly string[] EnglishFallbacks =
        {
            "Ow! My eye...",
            "Easy with that mouse!",
            "Yeah, you really like clicking me.",
            "That Goku scares me...",
            "Thanks for the game, Duque! <3",
            "Thanks for the attention...",
            "THAT'S ENOUGH!!!",
            ":(",
            ":((",
            ":(((",
            ":((((",
            ":(((((",
            "I genuinely don't know what to say...",
            "Weeeeeell, that's it! Enough...",
            "I ran out of lines to put here",
            ":3",
            "A true Helldiver!",
            "I made this mod with love <3",
            "This menu was a lot of work :/",
            "I should go to sleep...",
            "Have fun!!!",
        };

        private static int _nextIndex;

        public static int Count => EnglishFallbacks.Length;

        public static int TakeNextIndex()
        {
            int current = _nextIndex;
            _nextIndex = (_nextIndex + 1) % EnglishFallbacks.Length;
            return current;
        }

        public static string Resolve(int zeroBasedIndex)
        {
            int safeIndex = zeroBasedIndex >= 0 && zeroBasedIndex < EnglishFallbacks.Length
                ? zeroBasedIndex
                : 0;
            string id = "aqua.welcome.secret." +
                (safeIndex + 1).ToString("00", CultureInfo.InvariantCulture);
            return ExternalLocalization.Get(id, EnglishFallbacks[safeIndex]);
        }
    }
}
