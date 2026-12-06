using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommandLine;
using NeoSmart.Caching.Sqlite;
using ShowdownReplayScouter.Core.Util;

namespace ShowdownReplayScouter.Cmd
{
    public static class Program
    {
        [Verb("scout", isDefault: true, HelpText = "Scouts the replays of users or links.")]
        public class Options
        {
            [Option(
                'u',
                "users",
                Required = false,
                Default = null,
                HelpText = "The users you want to interpret the replays from."
            )]
            public IEnumerable<string> Users { get; set; }

            [Option(
                't',
                "tiers",
                Required = false,
                Default = null,
                HelpText = "The tiers you want to look at."
            )]
            public IEnumerable<string> Tiers { get; set; }

            [Option(
                'o',
                "opponents",
                Required = false,
                Default = null,
                HelpText = "The opponents your users should have fought."
            )]
            public IEnumerable<string> Opponents { get; set; }

            [Option(
                'l',
                "links",
                Required = false,
                Default = null,
                HelpText = "The links you want to analyze."
            )]
            public IEnumerable<Uri> Links { get; set; }

            [Option('f', "file", Required = true, HelpText = "The file you want to write to.")]
            public string File { get; set; }
        }

        [Verb(
            "reference",
            HelpText = "Writes the teams and details read from replay logs, for other readers to compare with."
        )]
        public class ReferenceOptions
        {
            [Value(0, Required = true, MetaName = "logs", HelpText = "The folder of replay logs.")]
            public string Logs { get; set; }

            [Value(1, Required = true, MetaName = "output", HelpText = "The folder to write to.")]
            public string Output { get; set; }
        }

        public static void Main(string[] args)
        {
            Parser
                .Default.ParseArguments<Options, ReferenceOptions>(args)
                .WithParsed<ReferenceOptions>(o => ReferenceFiles.Write(o.Logs, o.Output))
                .WithParsed<Options>(o =>
                {
                    if (o.Links?.Any() == false && o.Users?.Any() == false)
                    {
                        Console.WriteLine("Either a user or replays have to be provided!");
                        return;
                    }

                    SQLitePCL.Batteries_V2.Init();

                    var replayScouter = new Core.ReplayScouter.ShowdownReplayScouter(
                        new SqliteCache(
                            new SqliteCacheOptions()
                            {
                                MemoryOnly = false,
                                CachePath = "ShowdownReplayScouter.db",
                            }
                        )
                    );
                    var scoutingRequest = new Core.Data.ScoutingRequest()
                    {
                        Users = o.Users,
                        Tiers = o.Tiers,
                        Links = o.Links,
                        Opponents = o.Opponents,
                    };
                    var result = replayScouter.ScoutReplays(scoutingRequest);

                    var output = OutputPrinter.Print(scoutingRequest, result.Teams);

                    var f = new FileInfo(o.File);
                    if (f.Exists)
                    {
                        f.Delete();
                    }
                    File.WriteAllText(o.File, output);
                });
        }
    }
}
