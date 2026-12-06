using System;
using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis
{
    /// <summary>
    /// The team of the scouted player that is built up while analyzing a replay log.
    /// </summary>
    internal sealed class AnalysisContext(
        Team team,
        PlayerInfo playerInfo,
        Replay? replay,
        MoveRules moveRules
    )
    {
        public Team Team { get; } = team;
        public PlayerInfo PlayerInfo { get; } = playerInfo;
        public Replay? Replay { get; } = replay;
        public MoveRules MoveRules { get; } = moveRules;

        /// <summary>
        /// Maps the nickname used in idents ("p1a: Nickname") to the Pokemon.
        /// </summary>
        public Dictionary<string, Pokemon> Nicknames { get; } = [];

        /// <summary>
        /// The turn the log is at, 0 before the first one.
        /// </summary>
        public int Turn { get; set; }

        /// <summary>
        /// The log showed a team preview ("|teampreview|"), so the lead was a choice and is not part of the team.
        /// </summary>
        public bool TeamPreview { get; set; }

        /// <summary>
        /// Pokemon of either player transformed into another one (Transform, Imposter) by <see cref="PokemonIdent.Key"/>,
        /// until they switch out: the moves and abilities they show are those of the copied Pokemon, which is null if
        /// it is not one of the scouted player.
        /// </summary>
        public Dictionary<string, Pokemon?> Transformed { get; } = [];

        /// <summary>
        /// Pokemon of either player holding an ability they did not bring (Trace, Skill Swap, Mummy) by
        /// <see cref="PokemonIdent.Key"/>, until they switch out.
        /// </summary>
        public HashSet<string> Borrowing { get; } = [];

        /// <summary>
        /// Pokemon the battle turned into a form with other abilities (e.g. a Mega Evolution):
        /// an ability shown afterwards belongs to the form, not to the set.
        /// </summary>
        public HashSet<Pokemon> Reformed { get; } = [];

        /// <summary>
        /// Pokemon currently holding an item they did not bring (e.g. after Trick).
        /// </summary>
        public HashSet<Pokemon> ForeignItemHolders { get; } = [];

        /// <summary>
        /// Whether the ident ("p1a: Nick") belongs to the scouted player.
        /// </summary>
        public bool IsOwn(string? ident, out string position, out string nickname)
        {
            return PokemonIdent.TryParse(ident, out position, out nickname)
                && position.StartsWith(PlayerInfo.PlayerValue!);
        }

        /// <summary>
        /// Returns the Pokemon of the scouted player for an ident, adding it if it is not known yet.
        /// </summary>
        public Pokemon? Resolve(string? ident)
        {
            if (!IsOwn(ident, out _, out var nickname))
            {
                return null;
            }
            return Nicknames.TryGetValue(nickname, out var pokemon)
                ? pokemon
                : AddMonIfNotExists(nickname);
        }

        /// <summary>
        /// Returns the already identified Pokemon of the scouted player for an ident.
        /// </summary>
        public Pokemon? Find(string? ident)
        {
            return IsOwn(ident, out _, out var nickname)
                ? Nicknames.GetValueOrDefault(nickname)
                : null;
        }

        /// <summary>
        /// The Pokemon a move or ability shown by the ident belongs to: the copied one for a transformed Pokemon.
        /// </summary>
        public Pokemon? OwnerOf(string? ident)
        {
            var key = PokemonIdent.Key(ident);
            return key is not null && Transformed.TryGetValue(key, out var copied)
                ? copied
                : Resolve(ident);
        }

        /// <summary>
        /// Adds an ability the ident showed to the set it belongs to; a borrowed ability, the ability of a form
        /// the battle brought and an ability announced as part of another one belong to no set.
        /// </summary>
        public void RevealAbility(string? ident, string? ability)
        {
            ability = ability?.Trim();
            var key = PokemonIdent.Key(ident);
            if (string.IsNullOrEmpty(ability) || key is null || Borrowing.Contains(key))
            {
                return;
            }
            var owner = OwnerOf(ident);
            if (
                owner is null
                || Reformed.Contains(owner)
                || AbilityRules.IsAnnouncedBy(owner.Ability, ability)
            )
            {
                return;
            }
            owner.RevealAbility(AbilityRules.NameFor(owner.FormName ?? owner.Name, ability));
        }

        private Pokemon AddMonIfNotExists(string pokemonCandidate)
        {
            var pokemonList = Team.Pokemon;
            var pokemon = pokemonList.FirstOrDefault(
                (pokemon) =>
                    pokemon.Name == pokemonCandidate
                    || pokemon.FormName == pokemonCandidate
                    || pokemon.AltNames.Any((altName) => altName == pokemonCandidate)
            );
            if (pokemon == null)
            {
                // A form of a known Pokemon, e.g. "Zoroark-Hisui" or "Tauros-Paldea-Combat"
                pokemon = pokemonList.FirstOrDefault(
                    (pokemon) => SpeciesForms.IsFormOf(pokemonCandidate, pokemon.Name)
                );
                if (pokemon != null)
                {
                    pokemon.FormName = pokemonCandidate;
                }
                else
                {
                    pokemon = new Pokemon() { Name = pokemonCandidate };
                    pokemonList.Add(pokemon);
                }
            }
            return pokemon;
        }
    }
}
