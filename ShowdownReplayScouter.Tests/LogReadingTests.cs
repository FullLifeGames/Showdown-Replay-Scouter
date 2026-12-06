#nullable enable

using System;
using System.Linq;
using NUnit.Framework;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.ReplayAnalyzers;

namespace ShowdownReplayScouter.Tests
{
    /// <summary>
    /// The reading rules on short logs: the same cases as replay-scout's specs in PS-Dashboard,
    /// which reads replays by the same rules.
    /// </summary>
    [TestFixture]
    public class LogReadingTests
    {
        private static readonly string[] Header =
        [
            "|player|p1|Alice|1|1500",
            "|player|p2|Bob|2|",
            "|gametype|singles",
            "|gen|9",
            "|tier|[Gen 9] OU",
        ];

        [Test]
        public void ATransformedPokemonShowsTheMovesAndAbilitiesOfThePokemonItCopied()
        {
            var (playerOne, playerTwo, _) = Read(
                [
                    .. Header,
                    "|switch|p1a: Ditto|Ditto|100/100",
                    "|switch|p2a: Gholdengo|Gholdengo|100/100",
                    "|-transform|p1a: Ditto|p2a: Gholdengo|[from] ability: Imposter",
                    "|turn|1",
                    "|move|p1a: Ditto|Make It Rain|p2a: Gholdengo",
                    "|-immune|p1a: Ditto|[from] ability: Good as Gold",
                    "|turn|2",
                ]
            );

            var ditto = Single(playerOne, "Ditto");
            Assert.That(ditto.Ability, Is.EqualTo("Imposter"));
            Assert.That(ditto.Moves, Is.Empty);
            var gholdengo = Single(playerTwo, "Gholdengo");
            Assert.That(gholdengo.Moves, Is.EqualTo(new[] { "Make It Rain" }));
            Assert.That(gholdengo.Ability, Is.EqualTo("Good as Gold"));
        }

        [TestCase("|-ability|p2a: Porygon|Rough Skin|[from] ability: Trace|[of] p1a: Chomp")]
        [TestCase(
            "|-ability|p2a: Porygon|Rough Skin",
            "|-ability|p2a: Porygon|Rough Skin|[from] ability: Trace|[of] p1a: Chomp"
        )]
        public void ACopiedAbilityBelongsToThePokemonItWasCopiedFrom(params string[] trace)
        {
            var (playerOne, playerTwo, _) = Duel(
                "Porygon2",
                [.. trace, "|-damage|p1a: Chomp|90/100|[from] ability: Rough Skin|[of] p2a: Porygon"]
            );

            Assert.That(Single(playerOne, "Garchomp").Ability, Is.EqualTo("Rough Skin"));
            Assert.That(Single(playerTwo, "Porygon2").Ability, Is.EqualTo("Trace"));
        }

        [TestCase("move: Skill Swap")]
        [TestCase("Skill Swap")]
        public void SkillSwapShowsTheAbilitiesBothBroughtAndNoneReceived(string effect)
        {
            var (playerOne, playerTwo, _) = Duel(
                "Gholdengo",
                [
                    "|move|p1a: Chomp|Skill Swap|p2a: Porygon",
                    $"|-activate|p1a: Chomp|{effect}|Good as Gold|Rough Skin|[of] p2a: Porygon",
                    "|-immune|p1a: Chomp|[from] ability: Good as Gold",
                ]
            );

            Assert.That(Single(playerOne, "Garchomp").Ability, Is.EqualTo("Rough Skin"));
            Assert.That(Single(playerTwo, "Gholdengo").Ability, Is.EqualTo("Good as Gold"));
        }

        [Test]
        public void MummyShowsTheAbilityTheAttackerLostAndNotTheOneItCaught()
        {
            var (playerOne, playerTwo, _) = Duel(
                "Cofagrigus",
                [
                    "|move|p1a: Chomp|Earthquake|p2a: Porygon",
                    "|-activate|p2a: Porygon|ability: Mummy|Rough Skin|[of] p1a: Chomp",
                    "|-ability|p1a: Chomp|Mummy",
                ]
            );

            Assert.That(Single(playerOne, "Garchomp").Ability, Is.EqualTo("Rough Skin"));
            Assert.That(Single(playerTwo, "Cofagrigus").Ability, Is.EqualTo("Mummy"));
        }

        [Test]
        public void TheAbilityOfAMegaEvolutionIsNoneOfTheSet()
        {
            var (playerOne, _, _) = Duel(
                "Gholdengo",
                [
                    "|detailschange|p1a: Chomp|Garchomp-Mega, F",
                    "|-mega|p1a: Chomp|Garchomp|Garchompite",
                    "|-ability|p1a: Chomp|Sand Force",
                ]
            );

            var garchomp = Single(playerOne, "Garchomp");
            Assert.That(garchomp.Item, Is.EqualTo("Garchompite"));
            Assert.That(garchomp.Ability, Is.Null);
        }

        [Test]
        public void AsOneIsNamedForItsSpeciesAndTheAbilitiesItAnnouncesAreItsParts()
        {
            var (playerOne, _, _) = Read(
                [
                    .. Header,
                    "|switch|p1a: Calyrex|Calyrex-Shadow|100/100",
                    "|-ability|p1a: Calyrex|As One",
                    "|-ability|p1a: Calyrex|Unnerve",
                    "|switch|p2a: Porygon|Gholdengo|100/100",
                    "|turn|1",
                    "|-ability|p1a: Calyrex|Grim Neigh|boost",
                ]
            );

            Assert.That(Single(playerOne, "Calyrex-Shadow").Ability, Is.EqualTo("As One (Spectrier)"));
        }

        [Test]
        public void ABerryEatenByBugBiteBelongsToThePokemonThatLostIt()
        {
            var (playerOne, playerTwo, _) = Duel(
                "Gholdengo",
                [
                    "|move|p1a: Chomp|Bug Bite|p2a: Porygon",
                    "|-enditem|p2a: Porygon|Sitrus Berry|[from] stealeat|[move] Bug Bite|[of] p1a: Chomp",
                    "|-heal|p1a: Chomp|100/100|[from] item: Sitrus Berry",
                ]
            );

            Assert.That(Single(playerOne, "Garchomp").Item, Is.Null);
            Assert.That(Single(playerTwo, "Gholdengo").Item, Is.EqualTo("Sitrus Berry"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AFlungBerryBelongsToThePokemonThatThrewIt(bool withEndItem)
        {
            string[] fling = withEndItem
                ? [
                    "|move|p1a: Chomp|Fling|p2a: Porygon",
                    "|-enditem|p1a: Chomp|Petaya Berry|[from] move: Fling",
                    "|-boost|p2a: Porygon|spa|1|[from] item: Petaya Berry",
                ]
                : [
                    "|move|p1a: Chomp|Fling|p2a: Porygon",
                    "|-damage|p2a: Porygon|97/100",
                    "|-boost|p2a: Porygon|spa|1|[from] item: Petaya Berry",
                    "|-enditem|p2a: Porygon|Weakness Policy",
                ];
            var (playerOne, playerTwo, _) = Duel("Gholdengo", fling);

            Assert.That(Single(playerOne, "Garchomp").Item, Is.EqualTo("Petaya Berry"));
            Assert.That(
                Single(playerTwo, "Gholdengo").Item,
                withEndItem ? Is.Null : Is.EqualTo("Weakness Policy")
            );
        }

        [Test]
        public void StickyBarbBelongsToThePokemonThatShowedNoOtherItem()
        {
            var (playerOne, playerTwo, _) = Duel(
                "Gholdengo",
                [
                    "|-damage|p2a: Porygon|88/100|[from] item: Sticky Barb",
                    "|-enditem|p1a: Chomp|Rocky Helmet|[from] move: Knock Off|[of] p2a: Porygon",
                    "|move|p1a: Chomp|Earthquake|p2a: Porygon",
                    "|-damage|p1a: Chomp|88/100|[from] item: Sticky Barb",
                ]
            );

            Assert.That(Single(playerOne, "Garchomp").Item, Is.EqualTo("Rocky Helmet"));
            Assert.That(Single(playerTwo, "Gholdengo").Item, Is.EqualTo("Sticky Barb"));
        }

        [Test]
        public void ADisguisedZoroarkLeadsAndTheItemItsDisguiseReceivedIsNotItsOwn()
        {
            var (_, playerTwo, details) = Read(
                [
                    .. Header,
                    "|switch|p1a: Chomp|Garchomp, F|100/100",
                    "|switch|p2a: Dragapult|Dragapult, F|100/100",
                    "|turn|1",
                    "|move|p2a: Dragapult|Trick|p1a: Chomp",
                    "|-activate|p2a: Dragapult|move: Trick|[of] p1a: Chomp",
                    "|-item|p1a: Chomp|Choice Scarf|[from] move: Trick",
                    "|-item|p2a: Dragapult|Custap Berry|[from] move: Trick",
                    "|move|p1a: Chomp|Knock Off|p2a: Dragapult",
                    "|replace|p2a: Zoroark|Zoroark-Hisui, M",
                    "|-end|p2a: Zoroark|Illusion",
                    "|-enditem|p2a: Zoroark|Custap Berry|[from] move: Knock Off|[of] p1a: Chomp",
                    "|turn|2",
                ]
            );

            var zoroark = Single(playerTwo, "Zoroark-Hisui");
            Assert.That(zoroark.Lead, Is.True);
            Assert.That(zoroark.Item, Is.EqualTo("Choice Scarf"));
            Assert.That(Single(playerTwo, "Dragapult").Lead, Is.False);
            Assert.That(details.Sides[1].Leads, Is.EqualTo(new[] { "Zoroark-Hisui" }));
            Assert.That(details.Sides[1].Brought, Is.EqualTo(new[] { "Zoroark-Hisui" }));
        }

        [Test]
        public void WithoutTeamPreviewEveryPokemonOnTheFieldAtTheStartLeads()
        {
            var (playerOne, _, details) = Read(
                [
                    "|player|p1|Alice|1|",
                    "|player|p2|Bob|2|",
                    "|gametype|doubles",
                    "|gen|4",
                    "|tier|[Gen 4] Doubles OU",
                    "|switch|p1a: Tyranitar|Tyranitar, M|100/100",
                    "|switch|p1b: Latias|Latias, F|100/100",
                    "|switch|p2a: Metagross|Metagross|100/100",
                    "|switch|p2b: Salamence|Salamence, M|100/100",
                    "|turn|1",
                    "|switch|p1a: Breloom|Breloom, M|100/100",
                    "|turn|2",
                ]
            );

            Assert.That(
                playerOne.Pokemon.Select((pokemon) => pokemon.ToString()),
                Is.EqualTo(new[] { "(Lead) Tyranitar", "(Lead) Latias", "Breloom" })
            );
            Assert.That(details.TeamPreview, Is.False);
            Assert.That(details.Sides[0].Leads, Is.EqualTo(new[] { "Tyranitar", "Latias" }));
        }

        [Test]
        public void WithTeamPreviewTheLeadIsNoPartOfTheTeamButOfTheDetails()
        {
            var (playerOne, _, details) = Read(
                [
                    "|player|p1|Alice|1|",
                    "|player|p2|Bob|2|",
                    "|gametype|doubles",
                    "|gen|9",
                    "|tier|[Gen 9] VGC 2025 Reg G",
                    "|rated|Tournament battle",
                    "|poke|p1|Incineroar, L50, M|",
                    "|poke|p1|Urshifu-*, L50|",
                    "|poke|p1|Flutter Mane, L50|",
                    "|poke|p1|Amoonguss, L50|",
                    "|poke|p2|Rillaboom, L50, M|",
                    "|poke|p2|Raging Bolt, L50|",
                    "|teampreview|4",
                    "|start",
                    "|switch|p1a: Incineroar|Incineroar, L50, M|100/100",
                    "|switch|p1b: Fist|Urshifu-Rapid-Strike, L50, F|100/100",
                    "|switch|p2a: Rillaboom|Rillaboom, L50, M|100/100",
                    "|switch|p2b: Raging Bolt|Raging Bolt, L50|100/100",
                    "|turn|1",
                    "|-terastallize|p1b: Fist|Water",
                    "|move|p1b: Fist|Surging Strikes|p2a: Rillaboom",
                    "|faint|p2a: Rillaboom",
                    "|switch|p1b: Amoonguss|Amoonguss, L50, M|100/100",
                    "|turn|2",
                    "|faint|p1a: Incineroar",
                    "|faint|p2b: Raging Bolt",
                    "|win|Alice",
                ]
            );

            Assert.That(playerOne.Pokemon.Any((pokemon) => pokemon.Lead), Is.False);
            Assert.That(details.Rated, Is.False);
            Assert.That(details.TeamPreview, Is.True);
            Assert.That(details.Turns, Is.EqualTo(2));
            Assert.That(details.Winner, Is.EqualTo("p1"));
            Assert.That(details.End, Is.EqualTo(GameEnds.Faint));
            var alice = details.Sides[0];
            Assert.That(alice.Leads, Is.EqualTo(new[] { "Incineroar", "Urshifu-Rapid-Strike" }));
            Assert.That(
                alice.Brought,
                Is.EqualTo(new[] { "Incineroar", "Urshifu-Rapid-Strike", "Amoonguss" })
            );
            Assert.That(alice.Tera?.Pokemon, Is.EqualTo("Urshifu-Rapid-Strike"));
            Assert.That(alice.Tera?.Type, Is.EqualTo("Water"));
            Assert.That(alice.Tera?.Turn, Is.EqualTo(1));
            Assert.That(
                details.Faints.Select((faint) => $"{faint.Side} {faint.Pokemon} {faint.Turn}"),
                Is.EqualTo(new[] { "p2 Rillaboom 1", "p1 Incineroar 2", "p2 Raging Bolt 2" })
            );
        }

        [Test]
        public void AnOpenTeamSheetGivesTheSetsAndNamesTheFormTheTeamPreviewHid()
        {
            var (playerOne, _, _) = Read(
                [
                    "|player|p1|Alice|1|",
                    "|player|p2|Bob|2|",
                    "|gametype|doubles",
                    "|gen|9",
                    "|tier|[Gen 9] VGC 2025 Reg G (Bo3)",
                    "|poke|p1|Rillaboom, L50, M|",
                    "|poke|p1|Urshifu-*, L50, F|",
                    "|teampreview|4",
                    "|showteam|p1|Bushy|Rillaboom|AssaultVest|GrassySurge|FakeOut,WoodHammer,Uturn|Adamant||M|||50|,,,,,Fire"
                        + "]Urshifu-Rapid-Strike||ChoiceScarf|UnseenFist|SurgingStrikes,CloseCombat|||F|||50|,,,,,Water",
                    "|start",
                    "|switch|p1a: Bushy|Rillaboom, L50, M|100/100",
                    "|move|p1a: Bushy|U-turn|p2a: Foe",
                ]
            );

            Assert.That(
                playerOne.Pokemon.Select((pokemon) => pokemon.ToString()),
                Is.EqualTo(new[] { "Rillaboom", "Urshifu-Rapid-Strike" })
            );
            var rillaboom = Single(playerOne, "Rillaboom");
            Assert.That(rillaboom.Item, Is.EqualTo("Assault Vest"));
            Assert.That(rillaboom.Ability, Is.EqualTo("Grassy Surge"));
            Assert.That(rillaboom.TeraType, Is.EqualTo("Fire"));
            Assert.That(rillaboom.Moves, Is.EqualTo(new[] { "Fake Out", "Wood Hammer", "U-turn" }));
            Assert.That(rillaboom.AltNames, Does.Contain("Bushy"));
            Assert.That(Single(playerOne, "Urshifu-Rapid-Strike").Item, Is.EqualTo("Choice Scarf"));
        }

        [Test]
        public void TheDetailsNameThePlayersTheirRatingsAndHowTheGameEnded()
        {
            var (_, _, details) = Duel(
                "Gholdengo",
                [
                    "|rated|",
                    "|-message|Bob forfeited.",
                    "|win|Alice",
                ]
            );

            Assert.That(details.Rated, Is.True);
            Assert.That(details.Gen, Is.EqualTo(9));
            Assert.That(details.End, Is.EqualTo(GameEnds.Forfeit));
            Assert.That(details.Sides.Select((side) => side.Player), Is.EqualTo(new[] { "Alice", "Bob" }));
            Assert.That(details.Sides[0].Rating, Is.EqualTo(1500));
            Assert.That(details.Sides[1].Rating, Is.Null);
            Assert.That(details.Turns, Is.EqualTo(1));
        }

        [Test]
        public void TheTeamsOfBothPlayersShareTheDetailsOfTheLog()
        {
            var (playerOne, playerTwo, details) = Duel("Gholdengo", ["|tie"]);

            Assert.That(playerOne.Replays.Single().Details, Is.SameAs(details));
            Assert.That(playerTwo.Replays.Single().Details, Is.SameAs(details));
            Assert.That(details.End, Is.EqualTo(GameEnds.Tie));
            Assert.That(details.Winner, Is.Null);
        }

        /// <summary>
        /// Garchomp ("Chomp") against <paramref name="opponent"/> ("Porygon"), from turn 1 on.
        /// </summary>
        private static (Team PlayerOne, Team PlayerTwo, GameDetails Details) Duel(
            string opponent,
            string[] lines
        )
        {
            return Read(
                [
                    .. Header,
                    "|switch|p1a: Chomp|Garchomp, F|100/100",
                    $"|switch|p2a: Porygon|{opponent}|100/100",
                    "|turn|1",
                    .. lines,
                ]
            );
        }

        private static (Team PlayerOne, Team PlayerTwo, GameDetails Details) Read(string[] lines)
        {
            var replay = new Replay
            {
                Id = "gen9ou-1",
                Format = "[Gen 9] OU",
                FormatId = "gen9ou",
                Link = new Uri("https://replay.pokemonshowdown.com/gen9ou-1"),
                Players = ["Alice", "Bob"],
            };
            var teams = new ShowdownReplayAnalyzer().AnalyzeLog(replay, string.Join("\n", lines));
            return (teams[0], teams[1], replay.Details!);
        }

        private static Pokemon Single(Team team, string name)
        {
            return team.Pokemon.Single((pokemon) => pokemon.Name == name || pokemon.FormName == name);
        }
    }
}
