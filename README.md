# Showdown Replay Scouter

This project is the code-base of the Pokémon Showdown Replay Scouter.

The aim of this project is to provide a tool for retrieving the teams someone on Pokémon Showdown has used easily.

A more detailed description: http://www.smogon.com/forums/threads/showdown-replay-scouter.3595090/

## Usage

Either use the command line application of the `ShowdownReplayScouter.Cmd` project or the `ShowdownReplayScouter.Forms` application, which you can also find under [Releases](https://github.com/FullLifeGames/Showdown-Replay-Scouter/releases).

### Reference files

PS-Dashboard's [`@fulllifegames/replay-scout`](https://github.com/FullLifeGames/PSDashboard/tree/master/packages/replay-scout) reads replays in the browser by the same rules as this reader. Its test holds it to files this reader writes: both teams and the details of each Game (leads, the Pokémon brought, Terastallization, faints, turns and how it ended). After a change to the reading, rewrite them from the logs in its `test/fixtures/csharp-reference/logs`:

```sh
dotnet run --project ShowdownReplayScouter.Cmd -- reference <logs> <expected>
```

The name tables (formes, Mega stones, Z-Crystals, packed names) are replay-scout's: `ReplayScoutTablesTests` compares them with a copy of its `src/data/dex-tables.json` in `ShowdownReplayScouter.Tests/Fixtures/ReplayScout/`. When replay-scout rebuilds its tables from a newer Dex, copy the file again and add what the test lists.

## Package

The code can be used as a Nuget package, which can be found [here](https://www.nuget.org/packages/ShowdownReplayScouter.Core/).

### Package Usage Examples

See how the tests use it [here](https://github.com/FullLifeGames/Showdown-Replay-Scouter/blob/master/ShowdownReplayScouter.Tests/TestShowdownReplayScouter.cs).
