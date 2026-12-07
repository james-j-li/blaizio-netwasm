using BlaizioNw.Ui;

namespace Site;

/// <summary>Made-up data for the dashboard example.</summary>
internal static class DashboardData
{
    public sealed record Week(string Label, double Signups, double Active);

    public sealed record Issue(string Key, string Title, string Status, string Priority, string Owner, string Updated);

    public sealed record Project(string Name, string Lead, int Progress, StatusTone Tone, string State, string Due);

    public sealed record Deployment(string Project, string Branch, string Commit, StatusTone Tone, string State, string Age);

    public sealed record Member(string Name, string Email, string Role, string Seen);

    public static readonly Week[] Weeks =
    [
        new("W1", 420, 1810), new("W2", 380, 1855), new("W3", 510, 1930), new("W4", 470, 2010),
        new("W5", 560, 2075), new("W6", 610, 2160), new("W7", 590, 2230), new("W8", 680, 2318),
    ];

    public static readonly string[] Statuses = ["Backlog", "Todo", "In progress", "Done"];

    public static readonly Issue[] Issues =
    [
        new("ACM-142", "Sign-in fails on Safari 17", "In progress", "Urgent", "Ada", "2h"),
        new("ACM-141", "Dark mode for the usage chart", "Todo", "Medium", "Grace", "5h"),
        new("ACM-139", "Export invoices to CSV", "Done", "Low", "Ada", "1d"),
        new("ACM-138", "Keyboard shortcuts sheet", "In progress", "Medium", "Linus", "1d"),
        new("ACM-135", "Rate limit the public API", "Todo", "High", "Margaret", "2d"),
        new("ACM-131", "Onboarding checklist", "Backlog", "Low", "Grace", "4d"),
        new("ACM-128", "Audit log retention setting", "Backlog", "Medium", "Linus", "6d"),
        new("ACM-125", "SSO with Entra ID", "Done", "High", "Margaret", "1w"),
    ];

    public static readonly Project[] Projects =
    [
        new("Atlas", "Ada Lovelace", 72, StatusTone.Success, "On track", "Dec 20"),
        new("Billing v2", "Grace Hopper", 41, StatusTone.Warning, "At risk", "Jan 15"),
        new("Mobile app", "Linus Torvalds", 18, StatusTone.Info, "Planning", "Mar 1"),
        new("Search", "Margaret Hamilton", 93, StatusTone.Success, "On track", "Dec 12"),
        new("Data export", "Ada Lovelace", 100, StatusTone.Primary, "Shipped", "Nov 28"),
        new("Status page", "Grace Hopper", 55, StatusTone.Danger, "Off track", "Dec 31"),
    ];

    public static readonly Deployment[] Deployments =
    [
        new("web", "main", "4f2a9c1", StatusTone.Success, "Ready", "2m"),
        new("api", "feat/rate-limit", "b81e3d0", StatusTone.Info, "Building", "4m"),
        new("web", "fix/safari-auth", "19ac7e2", StatusTone.Danger, "Failed", "38m"),
        new("docs", "main", "e02f56b", StatusTone.Success, "Ready", "3h"),
    ];

    public static readonly Member[] Members =
    [
        new("Ada Lovelace", "ada@acme.dev", "Owner", "Online"),
        new("Grace Hopper", "grace@acme.dev", "Admin", "5m ago"),
        new("Linus Torvalds", "linus@acme.dev", "Member", "1h ago"),
        new("Margaret Hamilton", "margaret@acme.dev", "Member", "Yesterday"),
    ];

    public static readonly NotificationItem[] Notifications =
    [
        new("n1", "Build failed on fix/safari-auth", "web · TypeError in AuthCallback.cs", "38m ago") { Tone = StatusTone.Danger, Href = DashboardExample.Base + "/activity" },
        new("n2", "Grace assigned you ACM-141", "Dark mode for the usage chart", "5h ago") { Href = DashboardExample.Base + "/issues" },
        new("n3", "Billing v2 is at risk", "2 of 5 milestones are late", "Yesterday") { Tone = StatusTone.Warning, Href = DashboardExample.Base + "/projects" },
        new("n4", "Weekly report is ready", Time: "Mon", Read: true),
    ];
}

/// <summary>Tabler Icons (MIT, outline) the example draws.</summary>
internal static class DashboardIcons
{
    public static readonly Icon Home = new("""<path d="M5 12l-2 0l9 -9l9 9l-2 0" /><path d="M5 12v7a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-7" /><path d="M9 21v-6a2 2 0 0 1 2 -2h2a2 2 0 0 1 2 2v6" />""", IconKind.Outline);

    public static readonly Icon Issues = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0" /><path d="M11 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" />""", IconKind.Outline);

    public static readonly Icon Folder = new("""<path d="M5 4h4l3 3h7a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-11a2 2 0 0 1 2 -2" />""", IconKind.Outline);

    public static readonly Icon Activity = new("""<path d="M3 12h4l3 8l4 -16l3 8h4" />""", IconKind.Outline);

    public static readonly Icon Settings = new("""<path d="M10.325 4.317c.426 -1.756 2.924 -1.756 3.35 0a1.724 1.724 0 0 0 2.573 1.066c1.543 -.94 3.31 .826 2.37 2.37a1.724 1.724 0 0 0 1.065 2.572c1.756 .426 1.756 2.924 0 3.35a1.724 1.724 0 0 0 -1.066 2.573c.94 1.543 -.826 3.31 -2.37 2.37a1.724 1.724 0 0 0 -2.572 1.065c-.426 1.756 -2.924 1.756 -3.35 0a1.724 1.724 0 0 0 -2.573 -1.066c-1.543 .94 -3.31 -.826 -2.37 -2.37a1.724 1.724 0 0 0 -1.065 -2.572c-1.756 -.426 -1.756 -2.924 0 -3.35a1.724 1.724 0 0 0 1.066 -2.573c-.94 -1.543 .826 -3.31 2.37 -2.37c1 .608 2.296 .07 2.572 -1.065" /><path d="M9 12a3 3 0 1 0 6 0a3 3 0 0 0 -6 0" />""", IconKind.Outline);

    public static readonly Icon Book = new("""<path d="M3 19a9 9 0 0 1 9 0a9 9 0 0 1 9 0" /><path d="M3 6a9 9 0 0 1 9 0a9 9 0 0 1 9 0" /><path d="M3 6l0 13" /><path d="M12 6l0 13" /><path d="M21 6l0 13" />""", IconKind.Outline);

    public static readonly Icon List = new("""<path d="M9 6l11 0" /><path d="M9 12l11 0" /><path d="M9 18l11 0" /><path d="M5 6l0 .01" /><path d="M5 12l0 .01" /><path d="M5 18l0 .01" />""", IconKind.Outline);

    public static readonly Icon Board = new("""<path d="M4 6a2 2 0 0 1 2 -2h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2z" /><path d="M10 4l0 16" /><path d="M14 4l0 16" />""", IconKind.Outline);

    public static readonly Icon Users = new("""<path d="M9 7m-4 0a4 4 0 1 0 8 0a4 4 0 1 0 -8 0" /><path d="M3 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2" /><path d="M16 3.13a4 4 0 0 1 0 7.75" /><path d="M21 21v-2a4 4 0 0 0 -3 -3.85" />""", IconKind.Outline);

    public static readonly Icon Coin = new("""<path d="M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0" /><path d="M14.8 9a2 2 0 0 0 -1.8 -1h-2a2 2 0 1 0 0 4h2a2 2 0 1 1 0 4h-2a2 2 0 0 1 -1.8 -1" /><path d="M12 7v10" />""", IconKind.Outline);

    public static readonly Icon Rocket = new("""<path d="M4 13a8 8 0 0 1 7 7a6 6 0 0 0 3 -5a9 9 0 0 0 6 -8a3 3 0 0 0 -3 -3a9 9 0 0 0 -8 6a6 6 0 0 0 -5 3" /><path d="M7 14a6 6 0 0 0 -3 6a6 6 0 0 0 6 -3" /><path d="M15 9m-1 0a1 1 0 1 0 2 0a1 1 0 1 0 -2 0" />""", IconKind.Outline);
}
