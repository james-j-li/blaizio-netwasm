using System.Globalization;
using System.Text;

namespace Ssr;

/// <summary>One job on the schedule: a name, whose it is (an index into the page's crew), when it starts and how many working hours.</summary>
public sealed record CrewJob(string Name, int Person, DateTime Start, int Hours);

/// <summary>
/// What the schedule page shows: one team's crew and their jobs around <see cref="Today"/>. The server reads it from its store
/// for each request and the page carries it to the browser as text (a keyed resource), so the browser's first render builds
/// the same schedule and hydrates the server's HTML. Today is the server's: the browser opens on the same day.
/// </summary>
public sealed record CrewSchedule(string Team, DateTime Today, IReadOnlyList<string> Crew, IReadOnlyList<CrewJob> Jobs)
{
    /// <summary>Lines: the team, today (yyyy-MM-dd), the crew (tab-separated), then one job a line.</summary>
    public static string Write(CrewSchedule s)
    {
        var sb = new StringBuilder();
        sb.Append(s.Team).Append('\n').Append(Day(s.Today)).Append('\n').Append(string.Join('\t', s.Crew)).Append('\n');
        foreach (var j in s.Jobs)
        {
            sb.Append(j.Name).Append('\t').Append(Int(j.Person)).Append('\t').Append(Day(j.Start)).Append('\t')
              .Append(Int(j.Start.Hour)).Append('\t').Append(Int(j.Hours)).Append('\n');
        }

        return sb.ToString();
    }

    public static CrewSchedule Read(string text)
    {
        var lines = text.Split('\n');
        var jobs = new List<CrewJob>();
        for (var i = 3; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            var f = lines[i].Split('\t');
            jobs.Add(new CrewJob(f[0], ToInt(f[1]), ToDay(f[2]).AddHours(ToInt(f[3])), ToInt(f[4])));
        }

        return new CrewSchedule(lines[0], ToDay(lines[1]), lines[2].Split('\t'), jobs);
    }

    // Plain digits, no culture: the browser app carries no culture data.
    private static string Int(int v) => v.ToString(CultureInfo.InvariantCulture);

    private static int ToInt(string s)
    {
        var v = 0;
        foreach (var c in s)
        {
            v = v * 10 + (c - '0');
        }

        return v;
    }

    private static string Day(DateTime d) => Int(d.Year) + "-" + (d.Month < 10 ? "0" : "") + Int(d.Month) + "-" + (d.Day < 10 ? "0" : "") + Int(d.Day);

    private static DateTime ToDay(string s) => new(ToInt(s[..4]), ToInt(s.Substring(5, 2)), ToInt(s.Substring(8, 2)));
}

/// <summary>Where the schedule page reads a team's schedule: the server from its store, the browser over HTTP.</summary>
public interface ICrewScheduleSource
{
    Task<CrewSchedule> LoadAsync(string team, CancellationToken ct);
}
