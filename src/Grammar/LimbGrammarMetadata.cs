using System;
using System.Collections.Generic;

namespace CasualtiesUnknownPTBR.Grammar
{
    /// <summary>O gênero é o de “braço” ou “pata”, não o de quem está falando.</summary>
    internal enum LimbGender
    {
        Masculine,
        Feminine
    }

    /// <summary>
    /// Limb.Awake monta os 15 IDs com gameObject.name + "Short". Uso o ID porque a última letra da
    /// tradução não garante o gênero.
    /// </summary>
    internal static class LimbGrammarMetadata
    {
        private static readonly IReadOnlyDictionary<string, LimbGender> Genders =
            new Dictionary<string, LimbGender>(StringComparer.Ordinal)
            {
                ["HeadShort"] = LimbGender.Feminine,
                ["UpTorsoShort"] = LimbGender.Masculine,
                ["DownTorsoShort"] = LimbGender.Feminine,
                ["UpArmFShort"] = LimbGender.Masculine,
                ["DownArmFShort"] = LimbGender.Masculine,
                ["HandFShort"] = LimbGender.Feminine,
                ["UpArmBShort"] = LimbGender.Masculine,
                ["DownArmBShort"] = LimbGender.Masculine,
                ["HandBShort"] = LimbGender.Feminine,
                ["ThighFShort"] = LimbGender.Feminine,
                ["CrusFShort"] = LimbGender.Feminine,
                ["FootFShort"] = LimbGender.Feminine,
                ["ThighBShort"] = LimbGender.Feminine,
                ["CrusBShort"] = LimbGender.Feminine,
                ["FootBShort"] = LimbGender.Feminine
            };

        /// <summary>
        /// Membros de outros mods precisam de uma entrada própria antes de usar as macros.
        /// </summary>
        public static bool TryGetGender(Limb limb, out string localeKey, out LimbGender gender)
        {
            localeKey = string.Empty;
            gender = default;
            if (limb == null || limb.gameObject == null)
            {
                return false;
            }

            localeKey = limb.gameObject.name + "Short";
            return Genders.TryGetValue(localeKey, out gender);
        }
    }
}
