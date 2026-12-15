using System.Linq;
using ShowdownReplayScouter.Core.Data;

namespace ShowdownReplayScouter.Api.Data
{
    [Serializable]
    public class ApiScoutingResult : ScoutingResult
    {
        public ApiScoutingResult() { }

        public ApiScoutingResult(ScoutingResult scoutingResult)
        {
            Teams = scoutingResult.Teams.ToList();
            // The response stays as it was: no client of the API shows the details of the Games yet
            foreach (var replay in Teams.SelectMany((team) => team.Replays))
            {
                replay.Details = null;
            }
        }

        public OutputObject? Outputs { get; set; }
    }
}
