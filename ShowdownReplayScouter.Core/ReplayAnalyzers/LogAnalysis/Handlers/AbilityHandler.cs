using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers
{
    /// <summary>
    /// Attributes revealed abilities to their holder, based on the "[from]" and "[of]" arguments,
    /// and keeps abilities a Pokemon copied or received (Trace, Role Play, Skill Swap, Mummy) out of its set.
    /// </summary>
    internal sealed class AbilityHandler : ILogLineHandler
    {
        /// <summary>
        /// Abilities that copy the ability of the [of] Pokemon ("|-ability|p1a: Holder|Copied|[from] ability: Trace|[of] p2a: Other").
        /// </summary>
        private static readonly HashSet<string> CopyingAbilities =
        [
            "Trace",
            "Receiver",
            "Power of Alchemy",
        ];

        /// <summary>
        /// Moves that swap the abilities of the user and the target.
        /// </summary>
        private static readonly HashSet<string> SwappingMoves = ["Skill Swap"];

        /// <summary>
        /// Abilities that pass themselves on to an attacker making contact.
        /// </summary>
        private static readonly HashSet<string> PassingAbilities = ["Mummy", "Lingering Aroma"];

        public void Handle(ProtocolLine line, AnalysisContext context)
        {
            if (!line.IsEffect || HandleAbilityChange(line, context))
            {
                return;
            }

            var (holder, ability) =
                line.From?.StartsWith("ability:") == true ? FromAbility(line) : AbilityArgument(line);
            context.RevealAbility(holder, ability);
        }

        private static bool HandleAbilityChange(ProtocolLine line, AnalysisContext context)
        {
            switch (line.Command)
            {
                case "-transform":
                    HandleTransform(line, context);
                    return true;
                case "-ability":
                    return HandleGivenAbility(line, context);
                case "-activate":
                    return HandleSkillSwap(line, context) || HandlePassedAbility(line, context);
                default:
                    return false;
            }
        }

        /// <summary>
        /// "|-transform|p1a: Ditto|p2a: Target|[from] ability: Imposter": Imposter is Ditto's own,
        /// the moves and abilities it shows afterwards are those of the Target.
        /// </summary>
        private static void HandleTransform(ProtocolLine line, AnalysisContext context)
        {
            context.RevealAbility(line.Main, EffectName(line.From, "ability:"));
            var key = PokemonIdent.Key(line.Main);
            var targetKey = PokemonIdent.Key(line.Arg(3));
            if (key is null || targetKey is null || key == targetKey)
            {
                return;
            }
            context.Transformed[key] = context.Transformed.TryGetValue(targetKey, out var copied)
                ? copied
                : context.Resolve(line.Arg(3));
        }

        /// <summary>
        /// "|-ability|p1a: Holder|Copied|[from] ability: Trace|[of] p2a: Other" and
        /// "|-ability|p1a: Holder|Given|Own|[from] move: Role Play|[of] p2a: Other": the Other has the given ability,
        /// the Holder only borrows it.
        /// </summary>
        private static bool HandleGivenAbility(ProtocolLine line, AnalysisContext context)
        {
            var from = line.From;
            if (
                !CopyingAbilities.Contains(EffectName(from, "ability:"))
                && from?.StartsWith("move:") != true
            )
            {
                return false;
            }

            var given = line.Arg(3);
            var own = line.Arg(4);
            var holder = context.Resolve(line.Main);
            if (holder is not null)
            {
                // Older logs let the copied ability announce itself on the line before
                holder.Ability = Alternatives.WithoutLast(holder.Ability, given);
            }
            context.RevealAbility(
                line.Main,
                own?.StartsWith('[') == true ? EffectName(from, "ability:") : own
            );
            context.RevealAbility(line.Of, given);
            Lend(context, line.Main);
            return true;
        }

        /// <summary>
        /// "|-activate|p1a: User|move: Skill Swap|Target's|User's|[of] p2a: Target",
        /// empty between allies and at times without "move:".
        /// </summary>
        private static bool HandleSkillSwap(ProtocolLine line, AnalysisContext context)
        {
            var effect = line.Arg(3) ?? "";
            if (effect.StartsWith("move:"))
            {
                effect = effect["move:".Length..];
            }
            if (!SwappingMoves.Contains(effect.Trim()))
            {
                return false;
            }

            context.RevealAbility(line.Of, line.Arg(4));
            context.RevealAbility(line.Main, line.Arg(5));
            Lend(context, line.Main);
            Lend(context, line.Of);
            return true;
        }

        /// <summary>
        /// "|-activate|p1a: Holder|ability: Mummy|Own|[of] p2a: Attacker", or
        /// "|-activate|p1a: Holder|ability: Mummy|p2a: Attacker|[ability] Own".
        /// </summary>
        private static bool HandlePassedAbility(ProtocolLine line, AnalysisContext context)
        {
            var ability = EffectName(line.Arg(3), "ability:");
            if (!PassingAbilities.Contains(ability))
            {
                return false;
            }

            var attacker = PokemonIdent.TryParse(line.Arg(4), out _, out _) ? line.Arg(4) : line.Of;
            context.RevealAbility(line.Main, ability);
            context.RevealAbility(attacker, line.AbilityKeyword ?? line.Arg(4));
            Lend(context, attacker);
            return true;
        }

        /// <summary>
        /// The Pokemon holds an ability it did not bring until it switches out.
        /// </summary>
        private static void Lend(AnalysisContext context, string? ident)
        {
            if (PokemonIdent.Key(ident) is string key)
            {
                context.Borrowing.Add(key);
            }
        }

        /// <summary>
        /// "[from] ability: X", usually held by the [of] Pokemon.
        /// </summary>
        private static (string? Holder, string Ability) FromAbility(ProtocolLine line)
        {
            var ability = EffectName(line.From, "ability:");
            var of = line.Of;
            switch (line.Command)
            {
                case "-item":
                    // Frisk reveals the item of the main Pokemon, Magician / Pickpocket steal it
                    return (ability == "Frisk" ? of : line.Main, ability);
                case "-heal":
                    // Absorbing abilities list the attacker as [of]
                    return (ability == "Hospitality" ? of : line.Main, ability);
                case "-enditem":
                    return (PokemonIdent.AreSame(of, line.Main) ? null : of, ability);
                default:
                    // e.g. weather, Flame Body, Toxic Chain
                    return (of ?? line.Main, ability);
            }
        }

        /// <summary>
        /// "ability: X" as argument ("|-activate|p1a: Holder|ability: X") or "|-ability|p1a: Holder|X".
        /// </summary>
        private static (string? Holder, string? Ability) AbilityArgument(ProtocolLine line)
        {
            var abilityPart = line
                .Parts.Skip(2)
                .FirstOrDefault((part) => part.StartsWith("ability:"));
            if (abilityPart is not null)
            {
                var ability = abilityPart["ability:".Length..].Trim();
                // "|-block|p1a: Target|ability: Flower Veil|[of] p1b: Holder"
                return (line.Command == "-block" ? line.Of ?? line.Main : line.Main, ability);
            }

            if (line.Command == "-ability" && line.From is null)
            {
                return (line.Main, line.Arg(3));
            }

            return (null, null);
        }

        private static string EffectName(string? effect, string prefix)
        {
            return effect?.StartsWith(prefix) == true ? effect[prefix.Length..].Trim() : "";
        }
    }
}
