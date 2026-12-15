using System;
using System.Collections.Generic;

namespace ShowdownReplayScouter.Core.Data
{
    /// <summary>
    /// How a Game went, for both players: read from the replay log once and shared by the teams of both players.
    /// Pokemon are named by the species they were brought as (<see cref="Pokemon.Name"/>, or the form a team
    /// preview hid behind "-*").
    /// </summary>
    [Serializable]
    public class GameDetails
    {
        public int Gen { get; set; }

        public string GameType { get; set; } = "singles";

        /// <summary>
        /// A ladder game ("|rated|" without a text); tournament battles are not rated.
        /// </summary>
        public bool Rated { get; set; }

        /// <summary>
        /// The players saw both teams before the first turn, so the lead was a choice and is not part of the team.
        /// </summary>
        public bool TeamPreview { get; set; }

        public int Turns { get; set; }

        /// <summary>
        /// The side that won ("p1", "p2"), null for a tie or a game without end.
        /// </summary>
        public string? Winner { get; set; }

        /// <summary>
        /// How the game ended: <see cref="GameEnds"/>.
        /// </summary>
        public string End { get; set; } = GameEnds.Unfinished;

        public IList<SideDetails> Sides { get; set; } = [];

        /// <summary>
        /// The Pokemon that fainted, in the order of the log.
        /// </summary>
        public IList<Faint> Faints { get; set; } = [];
    }

    /// <summary>
    /// The ways a Game ends.
    /// </summary>
    public static class GameEnds
    {
        /// <summary>The last Pokemon of a player fainted.</summary>
        public const string Faint = "faint";
        public const string Forfeit = "forfeit";

        /// <summary>A player ran out of time.</summary>
        public const string Timer = "timer";
        public const string Tie = "tie";

        /// <summary>The log has no winner, e.g. a battle that was saved before it ended.</summary>
        public const string Unfinished = "unfinished";
    }

    /// <summary>
    /// One player's side of a Game.
    /// </summary>
    [Serializable]
    public class SideDetails
    {
        /// <summary>"p1" or "p2".</summary>
        public string Side { get; set; } = null!;

        public string Player { get; set; } = "";

        /// <summary>The ladder rating the log gives the player at the start.</summary>
        public int? Rating { get; set; }

        /// <summary>The Pokemon on the field when the first turn began.</summary>
        public IList<string> Leads { get; set; } = [];

        /// <summary>The Pokemon sent into battle at least once.</summary>
        public IList<string> Brought { get; set; } = [];

        public Tera? Tera { get; set; }
    }

    /// <summary>
    /// The Terastallization of a side.
    /// </summary>
    [Serializable]
    public class Tera
    {
        public string Pokemon { get; set; } = null!;

        public string Type { get; set; } = null!;

        public int Turn { get; set; }
    }

    /// <summary>
    /// A Pokemon that fainted on a turn.
    /// </summary>
    [Serializable]
    public class Faint
    {
        public string Side { get; set; } = null!;

        public string Pokemon { get; set; } = null!;

        public int Turn { get; set; }
    }
}
