using System.Collections.Generic;
using System.Linq;
using ShowdownReplayScouter.Core.Data;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis
{
    /// <summary>
    /// Adds a used move to a Pokemon, Z-Moves reveal the Z-Crystal instead.
    /// </summary>
    internal sealed class MoveRules(
        IEnumerable<string> illegalMoves,
        IDictionary<string, string> itemTransformingMoves,
        IDictionary<string, string> zStatusMoveItems
    )
    {
        /// <summary>
        /// Adds the move to the set of <paramref name="owner"/>, a Z-Crystal it reveals to the item of <paramref name="user"/>;
        /// they differ for a transformed Pokemon, either is null if it is not one of the scouted player.
        /// </summary>
        public void Apply(Pokemon? user, Pokemon? owner, string move)
        {
            if (move.StartsWith("Z-") && move.Length > 2)
            {
                // Z-powered status moves, e.g. "Z-Metronome"
                move = move[2..];
                if (zStatusMoveItems.TryGetValue(move, out var zCrystal))
                {
                    user?.RevealItem(zCrystal);
                }
            }
            if (itemTransformingMoves.TryGetValue(move, out var item))
            {
                user?.RevealItem(item);
            }
            else if (
                owner is not null
                && !owner.Moves.Contains(move)
                && !illegalMoves.Contains(move)
            )
            {
                owner.Moves.Add(move);
            }
        }
    }
}
