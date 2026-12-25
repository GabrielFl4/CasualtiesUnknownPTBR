using System;
using System.Linq;

namespace CasualtiesUnknownPTBR.Core
{
    // Sorteio cada frase uma vez por ciclo. Com mais de uma opção, a última do ciclo anterior não pode
    // ser a primeira do próximo.
    internal static class LastStandCycle
    {
        internal static string? Draw(string[] sets, string history, Random random, out string nextHistory)
        {
            if (sets.Length == 0)
            {
                nextHistory = history;
                return null;
            }
            var shown = history.Split('|').Where(id => Array.IndexOf(sets, id) >= 0).Distinct().ToList();
            var available = sets.Where(id => !shown.Contains(id)).ToArray();
            if (available.Length == 0)
            {
                string last = shown[shown.Count - 1];
                shown.Clear();
                available = sets.Length == 1 ? sets : sets.Where(id => id != last).ToArray();
            }

            string choice = available[random.Next(available.Length)];
            shown.Add(choice);
            nextHistory = string.Join("|", shown);
            return choice;
        }
    }
}
