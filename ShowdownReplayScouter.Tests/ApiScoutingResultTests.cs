#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using ShowdownReplayScouter.Api.Data;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.ReplayAnalyzers;
using ShowdownReplayScouter.Core.TeamMergers;

namespace ShowdownReplayScouter.Tests
{
    /// <summary>
    /// The leads in the response of the API (issue 29).
    /// </summary>
    [TestFixture]
    public class ApiScoutingResultTests
    {
        private static readonly string[] Preview =
        [
            "|player|p1|Alice|1|",
            "|player|p2|Bob|2|",
            "|gametype|singles",
            "|gen|9",
            "|tier|[Gen 9] OU",
            "|clearpoke",
            "|poke|p1|Garchomp, F|",
            "|poke|p1|Greninja-*, M|",
            "|poke|p1|Kingambit, M|",
            "|poke|p2|Gholdengo|",
            "|teampreview",
            "|start",
        ];

        private static readonly string[] GarchompLeads =
        [
            .. Preview,
            "|switch|p1a: Chomp|Garchomp, F|100/100",
            "|switch|p2a: Gholdengo|Gholdengo|100/100",
            "|turn|1",
            "|switch|p1a: Kingambit|Kingambit, M|100/100",
            "|turn|2",
            "|win|Alice",
        ];

        private static readonly string[] KingambitLeads =
        [
            .. Preview,
            "|switch|p1a: Kingambit|Kingambit, M|100/100",
            "|switch|p2a: Gholdengo|Gholdengo|100/100",
            "|turn|1",
            "|win|Bob",
        ];

        [Test]
        public void ThePokemonThatLedIsMarkedAfterATeamPreview()
        {
            var teams = Respond(Read("gen9ou-1", GarchompLeads));

            Assert.That(LeadsOf(teams[0]), Is.EqualTo(new[] { "Garchomp" }));
            Assert.That(LeadsOf(teams[1]), Is.EqualTo(new[] { "Gholdengo" }));
        }

        [Test]
        public void ATeamWithDifferentLeadsStaysOneTeamWithBothMarked()
        {
            var teams = Respond(
                new ShowdownTeamMerger().MergeTeams(
                    [
                        Read("gen9ou-1", GarchompLeads)[0],
                        Read("gen9ou-2", KingambitLeads)[0],
                        Read("gen9ou-3", GarchompLeads)[0],
                    ]
                )
            );

            Assert.That(teams, Has.Count.EqualTo(1));
            Assert.That(teams[0].Replays, Has.Count.EqualTo(3));
            Assert.That(LeadsOf(teams[0]), Is.EquivalentTo(new[] { "Garchomp", "Kingambit" }));
        }

        [Test]
        public void ALeadWhoseFormThePreviewHidIsMarked()
        {
            var teams = Respond(
                Read(
                    "gen9ou-1",
                    [
                        .. Preview,
                        "|switch|p1a: Frog|Greninja, M|100/100",
                        "|switch|p2a: Gholdengo|Gholdengo|100/100",
                        "|turn|1",
                        "|detailschange|p1a: Frog|Greninja-Ash, M",
                        "|turn|2",
                    ]
                )
            );

            Assert.That(teams[0].Pokemon.Single((pokemon) => pokemon.Lead).AltNames, Does.Contain("Frog"));
        }

        [Test]
        public void TheResponseTellsWhoLedWhichGame()
        {
            var replay = Respond(Read("gen9ou-1", GarchompLeads))[0].Replays.Single();

            Assert.That(replay.Details!.Sides[0].Leads, Is.EqualTo(new[] { "Garchomp" }));
        }

        [TestCaseSource(nameof(Replays))]
        public void EveryLeadOfARecordedReplayIsMarked(string path)
        {
            var replay = JsonConvert.DeserializeObject<Replay>(File.ReadAllText(path))!;
            var log = JsonConvert.DeserializeAnonymousType(File.ReadAllText(path), new { log = "" })!.log;
            replay.Link = new Uri($"https://replay.pokemonshowdown.com/{replay.Id}");

            var teams = Respond(new ShowdownReplayAnalyzer().AnalyzeLog(replay, log));

            foreach (var (team, side) in teams.Zip(replay.Details!.Sides))
            {
                Assert.That(
                    team.Pokemon.Count((pokemon) => pokemon.Lead),
                    Is.EqualTo(side.Leads.Count),
                    $"{side.Side}: {string.Join(" + ", side.Leads)} in {team}"
                );
            }
        }

        private static IEnumerable<TestCaseData> Replays()
        {
            var fixtures = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures");
            return Directory
                .EnumerateFiles(fixtures, "*.json", SearchOption.AllDirectories)
                .Where((path) => File.ReadAllText(path).Contains("\"log\""))
                .Order()
                .Select((path) =>
                    new TestCaseData(path).SetArgDisplayNames(Path.GetFileNameWithoutExtension(path))
                );
        }

        private static IReadOnlyList<Team> Read(string id, string[] lines)
        {
            var replay = new Replay
            {
                Id = id,
                Format = "[Gen 9] OU",
                FormatId = "gen9ou",
                Link = new Uri($"https://replay.pokemonshowdown.com/{id}"),
                Players = ["Alice", "Bob"],
            };
            return new ShowdownReplayAnalyzer().AnalyzeLog(replay, string.Join("\n", lines));
        }

        private static List<Team> Respond(IEnumerable<Team> teams)
        {
            return new ApiScoutingResult(new ScoutingResult { Teams = teams }).Teams.ToList();
        }

        private static IEnumerable<string?> LeadsOf(Team team)
        {
            return team
                .Pokemon.Where((pokemon) => pokemon.Lead)
                .Select((pokemon) => pokemon.FormName ?? pokemon.Name);
        }
    }
}
