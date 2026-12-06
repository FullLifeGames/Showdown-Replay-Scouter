using System;
using System.Collections.Generic;
using System.Linq;

namespace ShowdownReplayScouter.Core.Data
{
    [Serializable]
    public class Replay
    {
        public string Id { get; set; } = null!;
        public string? P1 { get; set; }
        public string? P2 { get; set; }
        public string Format { get; set; } = null!;
        public int UploadTime { get; set; }
        public int Views { get; set; }
        public string? P1Id { get; set; }
        public string? P2Id { get; set; }
        public string FormatId { get; set; } = null!;
        public int? Rating { get; set; }
        public int Private { get; set; }
        public string? Password { get; set; }

        /// <summary>
        /// If a winner exists, it is present. If not or tie => null
        /// </summary>
        public string? Winner { get; set; }
        public bool WinForTeam { get; set; }
        public PlayerInfo? PlayerInfo { get; set; }
        public IEnumerable<string> Players { get; set; } = null!;
        public Uri Link { get; set; } = null!;

        /// <summary>
        /// How the game went for both players, read from the log; shared by the clones of both teams.
        /// </summary>
        public GameDetails? Details { get; set; }

        public Replay Clone()
        {
            return new Replay
            {
                Id = Id,
                P1 = P1,
                P2 = P2,
                Format = Format,
                UploadTime = UploadTime,
                Views = Views,
                P1Id = P1Id,
                P2Id = P2Id,
                FormatId = FormatId,
                Rating = Rating,
                Private = Private,
                Password = Password,
                Winner = Winner,
                WinForTeam = WinForTeam,
                PlayerInfo = PlayerInfo,
                Players = Players?.ToList() ?? [],
                Link = Link,
                Details = Details,
            };
        }
    }
}
