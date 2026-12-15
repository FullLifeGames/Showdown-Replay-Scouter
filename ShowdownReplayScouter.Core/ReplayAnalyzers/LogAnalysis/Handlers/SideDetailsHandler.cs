using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Data;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers
{
    /// <summary>
    /// Records how the Game went for the scouted player: leads, the Pokemon brought, the Terastallization and the
    /// faints. Runs after the <see cref="TeamHandler"/>, which identifies the Pokemon that switched in.
    /// </summary>
    internal sealed class SideDetailsHandler : ILogLineHandler
    {
        /// <summary>
        /// The Pokemon per position and whether its switch-in made it a lead, to give a disguised Zoroark's lead to it.
        /// </summary>
        private readonly Dictionary<string, (Pokemon Pokemon, bool MadeLead)> _active = [];
        private readonly HashSet<Pokemon> _leads = [];
        private readonly Dictionary<Pokemon, int> _switchIns = [];

        /// <summary>
        /// The form each Pokemon first came in as, which names a Pokemon the team preview hid behind "-*".
        /// </summary>
        private readonly Dictionary<Pokemon, string> _entryFormes = [];
        private readonly HashSet<string> _hiddenInPreview = [];
        private (Pokemon Pokemon, string Type, int Turn)? _tera;
        private readonly List<(int Line, Pokemon Pokemon, int Turn)> _faints = [];
        private int _line;

        public void Handle(ProtocolLine line, AnalysisContext context)
        {
            _line++;
            switch (line.Command)
            {
                case "poke":
                    var details = line.Arg(3);
                    if (line.Arg(2) == context.PlayerInfo.PlayerValue && details?.Contains("-*") == true)
                    {
                        _hiddenInPreview.Add(details.Split(',')[0].Replace("-*", ""));
                    }
                    break;
                case "switch":
                case "drag":
                case "replace":
                    HandleSwitch(line, context);
                    break;
                case "-terastallize":
                    var teraType = line.Arg(3)?.Trim();
                    if (context.Find(line.Arg(2)) is Pokemon terastallized && !string.IsNullOrEmpty(teraType))
                    {
                        _tera ??= (terastallized, teraType, context.Turn);
                    }
                    break;
                case "faint":
                    if (context.Find(line.Arg(2)) is Pokemon fainted)
                    {
                        _faints.Add((_line, fainted, context.Turn));
                    }
                    break;
            }
        }

        private void HandleSwitch(ProtocolLine line, AnalysisContext context)
        {
            if (
                !context.IsOwn(line.Arg(2), out var position, out var nickname)
                || context.Find(line.Arg(2)) is not Pokemon pokemon
            )
            {
                return;
            }

            var species = line.Arg(3)?.Split(',')[0];
            _entryFormes.TryAdd(pokemon, string.IsNullOrEmpty(species) ? nickname : species);
            _switchIns[pokemon] = _switchIns.GetValueOrDefault(pokemon) + 1;
            if (
                line.Command == "replace"
                && _active.TryGetValue(position, out var disguise)
                && disguise.Pokemon != pokemon
            )
            {
                // Illusion ended: the Zoroark came in, not the Pokemon it was disguised as
                _switchIns[disguise.Pokemon]--;
                if (disguise.MadeLead)
                {
                    _leads.Remove(disguise.Pokemon);
                    _leads.Add(pokemon);
                }
            }

            var madeLead = context.Turn == 0 && _leads.Add(pokemon);
            _active[position] = (pokemon, madeLead);
        }

        /// <summary>
        /// The side's details, with the faints and the line they were on to order them with the other side's.
        /// </summary>
        public (SideDetails Side, List<(int Line, Faint Faint)> Faints) Complete(
            AnalysisContext context
        )
        {
            var side = context.PlayerInfo.PlayerValue;
            var team = context.Team.Pokemon;
            var details = new SideDetails
            {
                Side = side,
                Leads = [.. team.Where(_leads.Contains).Select(NameOf)],
                Brought = [.. team.Where((pokemon) => _switchIns.GetValueOrDefault(pokemon) > 0).Select(NameOf)],
            };
            if (_tera is var (pokemon, type, turn))
            {
                details.Tera = new Tera { Pokemon = NameOf(pokemon), Type = type, Turn = turn };
            }
            var faints = _faints
                .Select((faint) => (faint.Line, new Faint { Side = side, Pokemon = NameOf(faint.Pokemon), Turn = faint.Turn }))
                .ToList();
            return (details, faints);
        }

        /// <summary>
        /// The species the Pokemon was brought as: its name, or the form it came in as if the team preview hid it.
        /// </summary>
        private string NameOf(Pokemon pokemon)
        {
            return
                pokemon.Name is string name
                && _hiddenInPreview.Contains(name)
                && _entryFormes.TryGetValue(pokemon, out var forme)
                ? forme
                : pokemon.Name ?? "";
        }
    }
}
