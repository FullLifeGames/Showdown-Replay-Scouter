using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers
{
    /// <summary>
    /// Tracks the items the Pokemon brought, ignoring items received by Trick, Thief, ...
    /// </summary>
    internal sealed class ItemHandler : ILogLineHandler
    {
        /// <summary>
        /// Items that hurt the attacker, so the damaged Pokemon is not the holder.
        /// </summary>
        private static readonly HashSet<string> AttackerDamagingItems =
        [
            "Rocky Helmet",
            "Jaboca Berry",
            "Rowap Berry",
        ];

        /// <summary>
        /// Effects that give a Pokemon an item it did not bring, the [of] Pokemon (if any) brought it.
        /// </summary>
        private static readonly HashSet<string> ItemTransferEffects =
        [
            "move: Thief",
            "move: Covet",
            "move: Bestow",
            "ability: Magician",
            "ability: Pickpocket",
            "ability: Pickup",
        ];

        /// <summary>
        /// Items that move to an attacker making contact without writing a line.
        /// </summary>
        private static readonly HashSet<string> PassedOnItems = ["Sticky Barb"];

        /// <summary>
        /// Moves that throw the user's item at the target.
        /// </summary>
        private static readonly HashSet<string> ThrowingMoves = ["Fling"];

        /// <summary>
        /// A berry a Pokemon of the scouted player ate or was hit with that was not its own
        /// (Bug Bite, Fling), until the turn ends.
        /// </summary>
        private (Pokemon Pokemon, string Item)? _eaten;

        /// <summary>
        /// The Fling of the current move: the item it throws belongs to the user, its effect shows on the target.
        /// </summary>
        private (string? User, string? Target)? _thrown;

        private string? _swapUser;
        private string? _swapTarget;
        private HashSet<Pokemon> _foreignItemHoldersBeforeSwap = [];

        public void Handle(ProtocolLine line, AnalysisContext context)
        {
            switch (line.Command)
            {
                case "move":
                    if (line.Arg(3) is "Trick" or "Switcheroo")
                    {
                        StartItemSwap(context, line.Arg(2), line.Arg(4));
                    }
                    _thrown = ThrowingMoves.Contains(line.Arg(3) ?? "")
                        ? (line.Arg(2), line.Arg(4))
                        : null;
                    break;
                case "turn":
                    _eaten = null;
                    _thrown = null;
                    break;
                case "-item":
                    HandleItemGain(line, context);
                    break;
                case "-enditem":
                    HandleEaten(line, context);
                    RevealItem(context, line.Main, line.Arg(3));
                    break;
                case "-mega":
                case "-burst":
                    // "|-mega|p1a: Nick|Venusaur|Venusaurite", "|-burst|p1a: Nick|Necrozma-Ultra|Ultranecrozium Z"
                    RevealItem(context, line.Main, line.Arg(4));
                    break;
                case "-activate":
                    HandleActivate(line, context);
                    break;
                default:
                    if (line.IsEffect)
                    {
                        HandleItemEffect(line, context);
                    }
                    break;
            }
        }

        private void HandleActivate(ProtocolLine line, AnalysisContext context)
        {
            var effect = line.Arg(3)?.Trim();
            if (effect is "move: Trick" or "move: Switcheroo")
            {
                StartItemSwap(context, line.Main, line.Of);
            }
            else if (effect == "move: Poltergeist")
            {
                // "|-activate|p1a: Target|move: Poltergeist|Item" reveals the item of the target
                RevealItem(context, line.Main, line.Arg(4));
            }
            else if (effect?.StartsWith("item:") == true)
            {
                RevealItem(context, line.Main, effect["item:".Length..]);
            }
        }

        /// <summary>
        /// "[from] item: Leftovers", for damage the [of] Pokemon holds e.g. the Rocky Helmet.
        /// </summary>
        private void HandleItemEffect(ProtocolLine line, AnalysisContext context)
        {
            var from = line.From;
            if (from?.StartsWith("item:") != true)
            {
                return;
            }
            var item = from["item:".Length..].Trim();
            var holder = line.Main;
            if (line.Command == "-damage" && line.Of is not null)
            {
                holder = line.Of;
            }
            else if (line.Command == "-damage" && AttackerDamagingItems.Contains(item))
            {
                holder = null;
            }
            var holderPokemon = context.Resolve(holder);
            if (
                PassedOnItems.Contains(item)
                && holderPokemon?.Item?.Split(Alternatives.Separator).Any((other) => other != item)
                    == true
            )
            {
                // Sticky Barb moves to an attacker without an item and writes no line:
                // a Pokemon that showed another item caught it
                return;
            }
            if (_eaten is var (eater, eatenItem) && eatenItem == item && eater == holderPokemon)
            {
                return;
            }
            if (
                _thrown is var (user, target)
                && PokemonIdent.Key(holder) is string holderKey
                && holderKey == PokemonIdent.Key(target)
            )
            {
                // A flung berry writes no line of its own: its effect on the target is the first sign of it
                holder = user;
                _thrown = null;
            }
            RevealItem(context, holder, item);
        }

        /// <summary>
        /// "|-enditem|p2a: Foe|Sitrus Berry|[from] stealeat|[move] Bug Bite|[of] p1a: Eater", or "[from] move: Fling":
        /// the eater or the target of Fling shows the effect of the berry next, though the berry was not its own.
        /// </summary>
        private void HandleEaten(ProtocolLine line, AnalysisContext context)
        {
            var from = line.From;
            var flung =
                from?.StartsWith("move:") == true
                && ThrowingMoves.Contains(from["move:".Length..].Trim());
            var eater =
                from == "stealeat" ? line.Of
                : flung ? _thrown?.Target
                : null;
            if (flung)
            {
                _thrown = null;
            }
            var pokemon = context.Resolve(eater);
            var item = line.Arg(3)?.Trim();
            if (pokemon is not null && !string.IsNullOrEmpty(item))
            {
                _eaten = (pokemon, item);
            }
        }

        private void HandleItemGain(ProtocolLine line, AnalysisContext context)
        {
            var item = line.Arg(3);
            var from = line.From;
            if (from is "move: Trick" or "move: Switcheroo")
            {
                var originalHolder = PokemonIdent.AreSame(line.Main, _swapUser)
                    ? _swapTarget
                    : _swapUser;
                var original = context.Resolve(originalHolder);
                if (original is not null && !_foreignItemHoldersBeforeSwap.Contains(original))
                {
                    original.RevealItem(item);
                }
                MarkForeignItemHolder(context, line.Main);
            }
            else if (from is not null && ItemTransferEffects.Contains(from))
            {
                RevealItem(context, line.Of, item);
                MarkForeignItemHolder(context, line.Main);
            }
            else
            {
                // Air Balloon, Frisk, Harvest, Recycle, ...
                RevealItem(context, line.Main, item);
            }
        }

        private void StartItemSwap(AnalysisContext context, string? user, string? target)
        {
            _swapUser = user;
            _swapTarget = target;
            _foreignItemHoldersBeforeSwap = [.. context.ForeignItemHolders];
        }

        private static void MarkForeignItemHolder(AnalysisContext context, string? ident)
        {
            var pokemon = context.Resolve(ident);
            if (pokemon is not null)
            {
                context.ForeignItemHolders.Add(pokemon);
            }
        }

        private void RevealItem(AnalysisContext context, string? ident, string? item)
        {
            item = item?.Trim();
            if (string.IsNullOrEmpty(item))
            {
                return;
            }
            var pokemon = context.Resolve(ident);
            if (pokemon is not null && !context.ForeignItemHolders.Contains(pokemon))
            {
                pokemon.RevealItem(item);
            }
        }
    }
}
