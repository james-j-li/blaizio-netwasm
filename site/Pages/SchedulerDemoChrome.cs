using NetWasm.UI;
using Scheduling.Demos;
using Scheduling.Timeline;
using static NetWasm.UI.Html;

namespace Site;

/// <summary>What surrounds a scheduler demo's timeline on its page. For now: the bare timeline.</summary>
internal sealed class SchedulerDemoChrome
{
    public static SchedulerDemoChrome For(FeatureDemo demo) => new();

    public string ModeName => "none";

    /// <summary>The demo's options, as the page wants them (<see cref="DemoContext.WrapOptions"/>).</summary>
    public TimelineOptions Wrap(TimelineOptions options) => options;

    public Content Toolbar(TimelineModel model) => Spread();

    public Node View(TimelineModel model) => new TimelineView(model).Render();

    public Content Overlays(TimelineModel model) => Spread();
}
