using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis.Handlers;

namespace ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis
{
    /// <summary>
    /// Reads how a Game went from its replay log, for both players.
    /// </summary>
    internal static partial class GameReader
    {
        private static readonly string[] Sides = ["p1", "p2"];

        public static GameDetails ReadDetails(string replayLog, MoveRules moveRules)
        {
            var lines = replayLog
                .Split('\n')
                .Select((raw) => new ProtocolLine(raw))
                .Where((line) => line.Parts.Length >= 2)
                .ToList();
            var details = new GameDetails();
            var players = new Dictionary<string, (string Name, int? Rating)>();
            string? winner = null;
            var tie = false;
            string? end = null;
            foreach (var line in lines)
            {
                var value = line.Arg(2) ?? "";
                switch (line.Command)
                {
                    case "player":
                        // The log repeats "|player|p1|" without a name when a player leaves
                        if (Sides.Contains(value) && !players.ContainsKey(value) && !string.IsNullOrEmpty(line.Arg(3)))
                        {
                            players[value] = (line.Arg(3)!, int.TryParse(line.Arg(5), out var rating) ? rating : null);
                        }
                        break;
                    case "gen":
                        details.Gen = int.TryParse(value, out var gen) ? gen : 0;
                        break;
                    case "tier" when details.Gen == 0 && GenOfFormat().Match(value) is { Success: true } match:
                        details.Gen = int.Parse(match.Groups[1].Value);
                        break;
                    case "gametype":
                        details.GameType = value;
                        break;
                    case "rated":
                        details.Rated = value.Length == 0;
                        break;
                    case "teampreview":
                        details.TeamPreview = true;
                        break;
                    case "turn":
                        details.Turns = int.TryParse(value, out var turn) ? turn : details.Turns;
                        break;
                    case "win":
                        winner = value;
                        break;
                    case "tie":
                        tie = true;
                        break;
                    case "-message" when value.EndsWith(" forfeited."):
                        end = GameEnds.Forfeit;
                        break;
                    case "-message" when value.EndsWith(" lost due to inactivity."):
                        end = GameEnds.Timer;
                        break;
                }
            }

            var faints = new List<(int Line, Faint Faint)>();
            foreach (var side in Sides)
            {
                var (sideDetails, sideFaints) = ReadSide(lines, side, moveRules);
                if (players.TryGetValue(side, out var player))
                {
                    sideDetails.Player = player.Name;
                    sideDetails.Rating = player.Rating;
                }
                details.Sides.Add(sideDetails);
                faints.AddRange(sideFaints);
            }
            details.Faints = [.. faints.OrderBy((faint) => faint.Line).Select((faint) => faint.Faint)];
            details.Winner = tie ? null : WinnerSide(details.Sides, winner);
            details.End =
                tie ? GameEnds.Tie
                : winner is null ? GameEnds.Unfinished
                : end ?? GameEnds.Faint;
            return details;
        }

        private static (SideDetails Side, List<(int Line, Faint Faint)> Faints) ReadSide(
            List<ProtocolLine> lines,
            string side,
            MoveRules moveRules
        )
        {
            var context = new AnalysisContext(
                new Team(),
                new PlayerInfo { PlayerName = "", PlayerValue = side },
                null,
                moveRules
            );
            var teamHandler = new TeamHandler();
            var sideHandler = new SideDetailsHandler();
            foreach (var line in lines)
            {
                ReplayLogAnalyzer.Track(line, context);
                teamHandler.Handle(line, context);
                sideHandler.Handle(line, context);
            }
            return sideHandler.Complete(context);
        }

        private static string? WinnerSide(IEnumerable<SideDetails> sides, string? winner)
        {
            if (winner is null)
            {
                return null;
            }
            return (
                sides.FirstOrDefault((side) => side.Player == winner)
                ?? sides.FirstOrDefault((side) => ToId(side.Player) == ToId(winner))
            )?.Side;
        }

        private static string ToId(string name)
        {
            return string.Concat(name.ToLowerInvariant().Where(char.IsAsciiLetterOrDigit));
        }

        [GeneratedRegex(@"Gen (\d+)")]
        private static partial Regex GenOfFormat();
    }
}
