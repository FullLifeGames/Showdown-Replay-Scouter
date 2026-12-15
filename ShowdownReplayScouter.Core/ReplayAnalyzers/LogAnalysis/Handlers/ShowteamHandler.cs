using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers
{
    /// <summary>
    /// An Open Team Sheet ("|showteam|p1|...", e.g. in VGC) gives the sets of the side, which replace what the log showed.
    /// </summary>
    internal sealed partial class ShowteamHandler : ILogLineHandler
    {
        /// <summary>
        /// One entry of a packed sheet: NICKNAME|SPECIES|ITEM|ABILITY|MOVES|NATURE|EVS|GENDER|IVS|SHINY|LEVEL|MISC.
        /// </summary>
        private sealed record Entry(
            string Name,
            string Species,
            string Item,
            string Ability,
            string[] Moves,
            string TeraType
        );

        public void Handle(ProtocolLine line, AnalysisContext context)
        {
            if (line.Command != "showteam" || line.Arg(2) != context.PlayerInfo.PlayerValue)
            {
                return;
            }

            var claimed = new HashSet<Pokemon>();
            foreach (var entry in Entries(line.ArgsFrom(3)))
            {
                Apply(context, entry, claimed);
            }
        }

        private static IEnumerable<Entry> Entries(string packed)
        {
            return packed
                .Split(']')
                .Select((text) =>
                {
                    var fields = text.Split('|');
                    string Field(int index) => fields.Length > index ? fields[index] : "";
                    var misc = Field(11).Split(',');
                    return new Entry(
                        Field(0),
                        Field(1),
                        Field(2),
                        Field(3),
                        Field(4).Split(',').Where((move) => move.Length > 0).ToArray(),
                        misc.Length > 5 ? misc[5] : ""
                    );
                })
                .Where((entry) => entry.Name.Length > 0 || entry.Species.Length > 0);
        }

        private static void Apply(AnalysisContext context, Entry entry, HashSet<Pokemon> claimed)
        {
            var team = context.Team.Pokemon;
            var nickname = entry.Species.Length > 0 ? entry.Name : null;
            var known = team.SelectMany((pokemon) => new[] { pokemon.Name, pokemon.FormName }).OfType<string>();
            var species =
                entry.Species.Length > 0 ? Unpack(entry.Species, EmptyTable, known) : entry.Name;
            var pokemon =
                (nickname is null ? null : context.Nicknames.GetValueOrDefault(nickname))
                ?? SpeciesPokemon(team, species, claimed);
            if (pokemon is null)
            {
                pokemon = new Pokemon { Name = species };
                team.Add(pokemon);
            }
            claimed.Add(pokemon);
            if (pokemon.FormName is null && pokemon.Name != species)
            {
                // The form the team preview hid behind "-*"
                pokemon.FormName = species;
            }
            if (nickname is not null && !pokemon.AltNames.Contains(nickname))
            {
                pokemon.AltNames.Add(nickname);
            }

            if (entry.Item.Length > 0)
            {
                pokemon.Item = Unpack(entry.Item, PackedNames.Items, Shown(team, (other) => other.Item));
            }
            if (entry.Ability.Length > 0)
            {
                pokemon.Ability = Unpack(
                    entry.Ability,
                    PackedNames.Abilities,
                    Shown(team, (other) => other.Ability)
                );
            }
            if (entry.TeraType.Length > 0)
            {
                pokemon.TeraType = entry.TeraType;
            }
            if (entry.Moves.Length > 0)
            {
                var shownMoves = team.SelectMany((other) => other.Moves).ToList();
                pokemon.Moves = entry
                    .Moves.Select((move) => Unpack(move, PackedNames.Moves, shownMoves))
                    .ToList();
            }
        }

        /// <summary>
        /// The Pokemon of the species, or the one whose form the team preview hid ("Urshifu" for "Urshifu-Rapid-Strike").
        /// </summary>
        private static Pokemon? SpeciesPokemon(
            ICollection<Pokemon> team,
            string species,
            HashSet<Pokemon> claimed
        )
        {
            var id = RegexUtil.Regex(species);
            var unclaimed = team.Where((pokemon) => !claimed.Contains(pokemon)).ToList();
            return unclaimed.FirstOrDefault(
                    (pokemon) =>
                        RegexUtil.Regex(pokemon.Name) == id
                        || (pokemon.FormName is not null && RegexUtil.Regex(pokemon.FormName) == id)
                )
                ?? unclaimed.FirstOrDefault((pokemon) => SpeciesForms.IsFormOf(species, pokemon.Name));
        }

        private static IEnumerable<string> Shown(
            IEnumerable<Pokemon> team,
            System.Func<Pokemon, string?> value
        )
        {
            return team.SelectMany((pokemon) => value(pokemon)?.Split(Alternatives.Separator) ?? []);
        }

        private static readonly Dictionary<string, string> EmptyTable = [];

        /// <summary>
        /// Showdown packs a name by dropping everything but letters and digits ("Heavy-Duty Boots" is "HeavyDutyBoots"):
        /// the name the log showed, else the table's, else the packed name split at its capitals.
        /// </summary>
        private static string Unpack(
            string packed,
            IReadOnlyDictionary<string, string> table,
            IEnumerable<string> shown
        )
        {
            if (packed.Length == 0)
            {
                return "";
            }
            var id = RegexUtil.Regex(packed);
            return shown.FirstOrDefault((name) => RegexUtil.Regex(name) == id)
                ?? (table.TryGetValue(packed, out var name) ? name : Capitals().Replace(packed, "$1 $2"));
        }

        [GeneratedRegex("([a-z0-9])([A-Z])")]
        private static partial Regex Capitals();
    }
}
