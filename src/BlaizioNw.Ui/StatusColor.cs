namespace BlaizioNw.Ui;

/// <summary>
/// The semantic colour of a control's filled state (checkbox, switch, slider, progress), published
/// as <c>data-color</c> for the styles. <see cref="Default"/> is the primary accent and emits nothing.
/// </summary>
public enum StatusColor
{
    Default,
    Success,
    Warning,
    Info,
    Destructive,
}

internal static class StatusColorExtensions
{
    /// <summary>The <c>data-color</c> value, or <see langword="null"/> for the default.</summary>
    public static string? ToAttribute(this StatusColor color) => color switch
    {
        StatusColor.Success => "success",
        StatusColor.Warning => "warning",
        StatusColor.Info => "info",
        StatusColor.Destructive => "destructive",
        _ => null,
    };
}
