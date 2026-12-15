using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis
{
    /// <summary>
    /// What the log shows of abilities that are no ability of the set, or that it names otherwise.
    /// The same tables as replay-scout's dex-tables.json and rules.json in PS-Dashboard,
    /// generated from the Pokémon Showdown species data.
    /// </summary>
    internal static class AbilityRules
    {
        /// <summary>
        /// Forms a battle brings (Mega Evolution, Primal Reversion, Ultra Burst, Terastallization, ...)
        /// whose abilities differ from those of the Pokemon that brought them.
        /// </summary>
        public static IReadOnlySet<string> AbilityChangingFormes { get; } =
            new HashSet<string>
            {
                "Abomasnow-Mega",
                "Absol-Mega",
                "Absol-Mega-Z",
                "Aerodactyl-Mega",
                "Aggron-Mega",
                "Alakazam-Mega",
                "Altaria-Mega",
                "Ampharos-Mega",
                "Audino-Mega",
                "Banette-Mega",
                "Barbaracle-Mega",
                "Baxcalibur-Mega",
                "Beedrill-Mega",
                "Blastoise-Mega",
                "Blaziken-Mega",
                "Camerupt-Mega",
                "Chandelure-Mega",
                "Charizard-Mega-X",
                "Charizard-Mega-Y",
                "Chesnaught-Mega",
                "Clefable-Mega",
                "Crabominable-Mega",
                "Crucibelle-Mega",
                "Darmanitan-Galar-Zen",
                "Darmanitan-Zen",
                "Delphox-Mega",
                "Diancie-Mega",
                "Dragalge-Mega",
                "Dragonite-Mega",
                "Drampa-Mega",
                "Eelektross-Mega",
                "Emboar-Mega",
                "Excadrill-Mega",
                "Falinks-Mega",
                "Feraligatr-Mega",
                "Floette-Mega",
                "Froslass-Mega",
                "Gallade-Mega",
                "Garchomp-Mega",
                "Garchomp-Mega-Z",
                "Gardevoir-Mega",
                "Gengar-Mega",
                "Glalie-Mega",
                "Glimmora-Mega",
                "Golisopod-Mega",
                "Golurk-Mega",
                "Greninja-Mega",
                "Groudon-Primal",
                "Gyarados-Mega",
                "Hawlucha-Mega",
                "Heatran-Mega",
                "Heracross-Mega",
                "Houndoom-Mega",
                "Kangaskhan-Mega",
                "Kyogre-Primal",
                "Lopunny-Mega",
                "Lucario-Mega",
                "Lucario-Mega-Z",
                "Malamar-Mega",
                "Manectric-Mega",
                "Mawile-Mega",
                "Medicham-Mega",
                "Meganium-Mega",
                "Meowstic-F-Mega",
                "Meowstic-M-Mega",
                "Metagross-Mega",
                "Mewtwo-Mega-X",
                "Mewtwo-Mega-Y",
                "Necrozma-Ultra",
                "Ogerpon-Cornerstone-Tera",
                "Ogerpon-Hearthflame-Tera",
                "Ogerpon-Teal-Tera",
                "Ogerpon-Wellspring-Tera",
                "Pidgeot-Mega",
                "Pinsir-Mega",
                "Pyroar-Mega",
                "Raichu-Mega-X",
                "Raichu-Mega-Y",
                "Rayquaza-Mega",
                "Sableye-Mega",
                "Salamence-Mega",
                "Sceptile-Mega",
                "Scizor-Mega",
                "Scolipede-Mega",
                "Scovillain-Mega",
                "Scrafty-Mega",
                "Sharpedo-Mega",
                "Skarmory-Mega",
                "Slowbro-Mega",
                "Staraptor-Mega",
                "Starmie-Mega",
                "Steelix-Mega",
                "Swampert-Mega",
                "Tatsugiri-Curly-Mega",
                "Tatsugiri-Droopy-Mega",
                "Tatsugiri-Stretchy-Mega",
                "Terapagos-Stellar",
                "Terapagos-Terastal",
                "Tyranitar-Mega",
                "Venusaur-Mega",
                "Victreebel-Mega",
                "Zygarde-Complete",
                "Zygarde-Mega",
            };

        /// <summary>
        /// Abilities the log shows without the part in brackets ("As One" for "As One (Spectrier)").
        /// </summary>
        internal static readonly Dictionary<(string Species, string Shown), string> SpeciesAbilityNames =
            new()
            {
                { ("Calyrex-Ice", "As One"), "As One (Glastrier)" },
                { ("Calyrex-Shadow", "As One"), "As One (Spectrier)" },
                { ("Ogerpon-Cornerstone-Tera", "Embody Aspect"), "Embody Aspect (Cornerstone)" },
                { ("Ogerpon-Hearthflame-Tera", "Embody Aspect"), "Embody Aspect (Hearthflame)" },
                { ("Ogerpon-Teal-Tera", "Embody Aspect"), "Embody Aspect (Teal)" },
                { ("Ogerpon-Wellspring-Tera", "Embody Aspect"), "Embody Aspect (Wellspring)" },
            };

        /// <summary>
        /// Abilities the log announces together with the abilities they consist of:
        /// "|-ability|p1a: Calyrex|As One", then "|-ability|p1a: Calyrex|Unnerve".
        /// </summary>
        private static readonly Dictionary<string, string[]> Announcements =
            new()
            {
                { "As One (Glastrier)", ["Unnerve", "Chilling Neigh"] },
                { "As One (Spectrier)", ["Unnerve", "Grim Neigh"] },
            };

        /// <summary>
        /// The name of the ability the species has, for the name the log shows.
        /// </summary>
        public static string NameFor(string? species, string shown)
        {
            return species is not null
                && SpeciesAbilityNames.TryGetValue((species, shown), out var name)
                ? name
                : shown;
        }

        /// <summary>
        /// Whether the shown ability is announced as part of one of the abilities already known.
        /// </summary>
        public static bool IsAnnouncedBy(string? known, string shown)
        {
            return (known?.Split(Alternatives.Separator) ?? [])
                .Any((ability) =>
                    Announcements.TryGetValue(ability, out var parts) && parts.Contains(shown)
                );
        }
    }
}
