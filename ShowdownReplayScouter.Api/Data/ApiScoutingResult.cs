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
            foreach (var team in Teams)
            {
                MarkLeads(team);
            }
        }

        public OutputObject? Outputs { get; set; }

        /// <summary>
        /// Marks every Pokemon that led at least one Game of the team. After a team preview the reader leaves
        /// <see cref="Pokemon.Lead"/> out, because the lead changes from Game to Game and would split one team
        /// into several; here the teams are put together already. Who led which Game is in the details of its
        /// replay.
        /// </summary>
        private static void MarkLeads(Team team)
        {
            foreach (var replay in team.Replays)
            {
                var side = replay.Details?.Sides.FirstOrDefault(
                    (side) => side.Side == replay.PlayerInfo?.PlayerValue
                );
                var marked = new HashSet<Pokemon>();
                foreach (var lead in side?.Leads ?? [])
                {
                    var unmarked = team.Pokemon.Where((pokemon) => !marked.Contains(pokemon)).ToList();
                    var pokemon =
                        unmarked.FirstOrDefault((pokemon) => pokemon.Name == lead)
                        ?? unmarked.FirstOrDefault((pokemon) => pokemon.FormName == lead);
                    if (pokemon is not null)
                    {
                        pokemon.Lead = true;
                        marked.Add(pokemon);
                    }
                }
            }
        }
    }
}
