#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using ShowdownReplayScouter.Core.Data;
using ShowdownReplayScouter.Core.ReplayAnalyzers;

namespace ShowdownReplayScouter.Cmd
{
    /// <summary>
    /// Writes what this reader reads from replay logs, so other readers can be held to it: PS-Dashboard's
    /// replay-scout compares its reading of the same logs with these files.
    /// </summary>
    public static class ReferenceFiles
    {
        private static readonly JsonSerializerSettings Settings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented,
        };

        /// <summary>
        /// Reads every replay log in <paramref name="input"/> ("id.log", or a replay's "id.json" with its "log")
        /// and writes "id.json" with both teams and the details of the Game to <paramref name="output"/>.
        /// </summary>
        public static int Write(string input, string output)
        {
            Directory.CreateDirectory(output);
            var analyzer = new ShowdownReplayAnalyzer();
            var files = Directory
                .EnumerateFiles(input)
                .Where((file) => file.EndsWith(".log") || file.EndsWith(".json"))
                .OrderBy((file) => file, StringComparer.Ordinal)
                .ToList();
            foreach (var file in files)
            {
                var id = Path.GetFileNameWithoutExtension(file);
                var log = file.EndsWith(".log")
                    ? File.ReadAllText(file)
                    : JObject.Parse(File.ReadAllText(file)).Value<string>("log");
                if (log is null)
                {
                    Console.Error.WriteLine($"{file}: no log");
                    continue;
                }
                var replay = new Replay
                {
                    Id = id,
                    Format = HeaderValue(log, "tier") ?? "",
                    FormatId = "",
                    Link = new Uri($"https://replay.pokemonshowdown.com/{id}"),
                    Players = [Player(log, "p1") ?? "", Player(log, "p2") ?? ""],
                };
                var teams = analyzer.AnalyzeLog(replay, log);
                var reference = new
                {
                    id,
                    details = replay.Details,
                    teams = teams.Select((team) => team.Pokemon.Select(PokemonOf)),
                };
                var json = JsonConvert.SerializeObject(reference, Settings).Replace("\r\n", "\n");
                File.WriteAllText(Path.Combine(output, $"{id}.json"), json + "\n");
            }
            Console.WriteLine($"{files.Count} reference files written to {output}");
            return 0;
        }

        private static string? HeaderValue(string log, string command)
        {
            return log.Split('\n')
                .Select((line) => line.TrimEnd('\r').Split('|'))
                .FirstOrDefault((parts) => parts.Length > 2 && parts[1] == command)?[2];
        }

        private static string? Player(string log, string side)
        {
            return log.Split('\n')
                .Select((line) => line.TrimEnd('\r').Split('|'))
                .FirstOrDefault((parts) =>
                    parts.Length > 3 && parts[1] == "player" && parts[2] == side && parts[3].Length > 0
                )?[3];
        }

        private static object PokemonOf(Pokemon pokemon)
        {
            return new
            {
                pokemon.Name,
                pokemon.FormName,
                pokemon.Ability,
                pokemon.Item,
                pokemon.TeraType,
                pokemon.Lead,
                pokemon.Moves,
            };
        }
    }
}
