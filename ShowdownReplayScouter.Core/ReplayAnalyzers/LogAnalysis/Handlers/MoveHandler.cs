using System.Collections.Generic;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers
{
    /// <summary>
    /// Tracks the moves of the set: used moves and moves revealed by "cant" or Forewarn.
    /// </summary>
    internal sealed class MoveHandler : ILogLineHandler
    {
        /// <summary>
        /// Moves that call a move which is not part of the set (in contrast to e.g. Sleep Talk).
        /// </summary>
        private static readonly HashSet<string> MoveCallingMoves =
        [
            "Metronome",
            "Assist",
            "Copycat",
            "Mirror Move",
            "Me First",
            "Magic Coat",
            "Nature Power",
            "Snatch",
        ];

        public void Handle(ProtocolLine line, AnalysisContext context)
        {
            switch (line.Command)
            {
                case "move":
                    HandleMove(line, context);
                    break;
                case "cant":
                    // "|cant|p1a: Nick|move: Taunt|Calm Mind", with Dazzling / Queenly Majesty
                    // "|cant|p1a: Holder|ability: Queenly Majesty|Extreme Speed|[of] p2a: Nick"
                    var preventedMove = line.Arg(4);
                    if (!string.IsNullOrWhiteSpace(preventedMove) && !preventedMove.StartsWith('['))
                    {
                        RevealMove(context, line.Of ?? line.Main, preventedMove);
                    }
                    break;
                case "-activate":
                    // "|-activate|p1a: Holder|ability: Forewarn|Move|[of] p2a: Nick"
                    if (line.Arg(3) == "ability: Forewarn")
                    {
                        RevealMove(context, line.Of, line.Arg(4));
                    }
                    break;
            }
        }

        private static void HandleMove(ProtocolLine line, AnalysisContext context)
        {
            var move = line.Arg(3);
            var ident = line.Arg(2);
            if (move is null || context.OwnerOf(ident) is null && context.Resolve(ident) is null)
            {
                return;
            }

            var from = line.From;
            if (from is not null)
            {
                if (from.StartsWith("ability:"))
                {
                    // Moves used by an ability (e.g. Magic Bounce, Dancer) are not part of the set
                    context.RevealAbility(ident, from["ability:".Length..]);
                    return;
                }
                if (from.Contains("Magic Bounce"))
                {
                    context.RevealAbility(ident, "Magic Bounce");
                    return;
                }
                var source = from.StartsWith("move:") ? from["move:".Length..].Trim() : from;
                if (MoveCallingMoves.Contains(source))
                {
                    // Only e.g. Metronome itself is part of the set, not the move it called
                    return;
                }
            }

            if (move.StartsWith("Max ") || move.StartsWith("G-Max "))
            {
                // Max Moves do not reveal the move they are based on
                return;
            }

            RevealMove(context, ident, move);
        }

        /// <summary>
        /// A transformed Pokemon uses the moves of the Pokemon it copied, so they belong to that one's set;
        /// the Z-Crystal of a Z-Move stays with the user.
        /// </summary>
        private static void RevealMove(AnalysisContext context, string? ident, string? move)
        {
            move = move?.Trim();
            if (!string.IsNullOrEmpty(move))
            {
                context.MoveRules.Apply(context.Resolve(ident), context.OwnerOf(ident), move);
            }
        }
    }
}
