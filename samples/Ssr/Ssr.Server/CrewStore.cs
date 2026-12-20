using Ssr;

/// <summary>
/// The jobs of every team, made up deterministically: 100 people in ten teams of ten, the store's jobs shared out among
/// them over a year around today, each one to three working days at a whole hour between 08:00 and 15:00. A request reads
/// one team's jobs from four weeks before today to six after (a database would answer the same query from an index).
/// </summary>
internal sealed class CrewStore : ICrewScheduleSource
{
    private const int TeamSize = 10;
    private const int People = 100;
    private static readonly string[] First = ["Ada", "Ben", "Cleo", "Dan", "Eva", "Finn", "Gus", "Hana", "Ivo", "Jun"];
    private static readonly string[] Work = ["Survey", "Framing", "Wiring", "Plumbing", "Drywall", "Painting", "Inspection", "Roofing", "Tiling", "Fit-out"];

    private readonly DateTime _today;
    private readonly string[] _people = new string[People];
    private readonly CrewJob[][] _byPerson = new CrewJob[People][];

    public CrewStore(int events, DateTime today)
    {
        _today = today.Date;
        var start = _today.AddDays(-182);
        var left = events;
        for (var p = 0; p < People; p++)
        {
            // Names differ between teams (the smoke check tells pages apart by them).
            _people[p] = First[p % TeamSize] + " " + (char)('A' + p / TeamSize);
            var count = left / (People - p);
            left -= count;
            var list = new CrewJob[count];
            var rng = (uint)(p * 2654435761u + 1);
            for (var i = 0; i < count; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                var days = 1 + (int)(rng >> 28) % 3;
                var at = start.AddDays(Math.Floor(365.0 * i / count)).AddHours(8 + (int)(rng >> 20 & 7));
                list[i] = new CrewJob(Work[(p + i) % Work.Length] + " " + (i + 1), p % TeamSize, at, days * 8);
            }

            _byPerson[p] = list;
        }
    }

    public async Task<CrewSchedule> LoadAsync(string team, CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        var t = int.TryParse(team, out var n) ? Math.Clamp(n, 1, People / TeamSize) : 1;
        var from = _today.AddDays(-28);
        var to = _today.AddDays(42);
        var crew = new List<string>();
        var jobs = new List<CrewJob>();
        for (var p = (t - 1) * TeamSize; p < t * TeamSize; p++)
        {
            crew.Add(_people[p]);
            foreach (var j in _byPerson[p])
            {
                if (j.Start >= from && j.Start < to)
                {
                    jobs.Add(j);
                }
            }
        }

        return new CrewSchedule(t.ToString(System.Globalization.CultureInfo.InvariantCulture), _today, crew, jobs);
    }
}
