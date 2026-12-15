#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using ShowdownReplayScouter.Core.ReplayAnalyzers;
using ShowdownReplayScouter.Core.ReplayAnalyzers.LogAnalysis;

namespace ShowdownReplayScouter.Tests
{
    /// <summary>
    /// The reader's name tables against those of PS-Dashboard's replay-scout, which reads replays in
    /// the browser by the same rules. Fixtures/ReplayScout/dex-tables.json is a copy of
    /// packages/replay-scout/src/data/dex-tables.json from replay-scout 1.2.2. When replay-scout
    /// rebuilds its tables from a newer Dex, copy the file again and add what these tests list.
    /// </summary>
    [TestFixture]
    public class ReplayScoutTablesTests
    {
        private static JsonElement Table(string name)
        {
            var path = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "Fixtures",
                "ReplayScout",
                "dex-tables.json"
            );
            return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty(name);
        }

        private static IEnumerable<string> Names(string name) =>
            Table(name).EnumerateArray().Select(entry => entry.GetString()!);

        private static IEnumerable<string> Pairs(string name) =>
            Table(name).EnumerateObject().Select(entry => $"{entry.Name} → {entry.Value.GetString()}");

        private static IEnumerable<string> Pairs(IEnumerable<KeyValuePair<string, string>> table) =>
            table.Select(entry => $"{entry.Key} → {entry.Value}");

        /// <summary>
        /// Status moves from Generation 8 and 9. National Dex formats allow Z-Crystals, and the
        /// simulator Z-powers any status move of the crystal's type, so a log can show them with
        /// "|-zpower|". replay-scout 1.2.2 builds its table from the Generation 7 Dex and leaves
        /// them out; this reader keeps them until replay-scout has them too.
        /// </summary>
        private static readonly string[] ZStatusMovesReplayScoutLacks =
        [
            "Burning Bulwark", "Chilly Reception", "Clangorous Soul", "Coaching", "Corrosive Gas",
            "Court Change", "Decorate", "Doodle", "Dragon Cheer", "Fillet Away", "Jungle Healing",
            "Life Dew", "Lunar Blessing", "Magic Powder", "No Retreat", "Obstruct", "Octolock",
            "Power Shift", "Revival Blessing", "Shed Tail", "Shelter", "Silk Trap", "Snowscape",
            "Spicy Extract", "Stuff Cheeks", "Take Heart", "Tar Shot", "Teatime", "Tidy Up",
            "Victory Dance",
        ];

        private static void Same(
            IEnumerable<string> reader,
            IEnumerable<string> replayScout,
            IEnumerable<string>? onlyHere = null
        )
        {
            var ours = reader.ToHashSet();
            var theirs = replayScout.ToHashSet();
            Assert.Multiple(() =>
            {
                Assert.That(theirs.Except(ours).Order(), Is.Empty, "only in replay-scout");
                Assert.That(
                    ours.Except(theirs).Order(),
                    Is.EqualTo((onlyHere ?? []).Order()),
                    "only in this reader"
                );
            });
        }

        [Test]
        public void TheFormesWhoseAbilitiesDifferAreReplayScouts() =>
            Same(AbilityRules.AbilityChangingFormes, Names("abilityChangingFormes"));

        [Test]
        public void TheItemsOfTheFormesAreReplayScouts() =>
            Same(Pairs(MegaStones.Items), Pairs("formeItems"));

        [Test]
        public void TheZCrystalsOfTheZMovesAreReplayScouts() =>
            Same(Pairs(new ShowdownReplayAnalyzer().ItemTransformingMoves), Pairs("zMoveCrystals"));

        [Test]
        public void TheZCrystalsOfTheZStatusMovesAreReplayScoutsAndTheNewerStatusMoves() =>
            Same(
                Pairs(ZStatusMoves.Crystals),
                Pairs("zStatusCrystals"),
                Pairs(
                    ZStatusMoves.Crystals.Where(entry =>
                        ZStatusMovesReplayScoutLacks.Contains(entry.Key)
                    )
                )
            );

        [Test]
        public void TheHyphenatedSpeciesAreReplayScouts() =>
            Same(SpeciesForms.HyphenatedSpecies, Names("hyphenatedSpecies"));

        [Test]
        public void TheAbilityNamesOfASpeciesAreReplayScouts() =>
            Same(
                AbilityRules.SpeciesAbilityNames.Select(entry =>
                    $"{entry.Key.Species}: {entry.Key.Shown} → {entry.Value}"
                ),
                Table("speciesAbilityNames")
                    .EnumerateObject()
                    .SelectMany(species =>
                        species.Value.EnumerateObject()
                            .Select(shown => $"{species.Name}: {shown.Name} → {shown.Value.GetString()}")
                    )
            );

        [Test]
        public void ThePackedNamesAreReplayScouts()
        {
            Same(Pairs(PackedNames.Moves), Pairs("packedMoves"));
            Same(Pairs(PackedNames.Items), Pairs("packedItems"));
            Same(Pairs(PackedNames.Abilities), Pairs("packedAbilities"));
        }
    }
}
