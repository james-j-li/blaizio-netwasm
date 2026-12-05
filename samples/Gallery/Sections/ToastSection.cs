using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace Gallery.Sections;

internal static class ToastSection
{
    public const string Title = "Toast";

    public static Node Build()
    {
        var toast = ToastService.Current;
        var undone = new Signal<int>(0);
        string? loading = null;
        BzButton Btn(string id, string label, Action click) =>
            new() { Variant = ButtonVariant.Outline, Attributes = [Id(id)], OnClick = click, ChildContent = new Slot(() => label) };
        return Div(
            new BzToastProvider { CloseButton = true },
            Div(Class("row"),
            Btn("toast-default", "Default", () => toast.Show("Event has been created", new ToastOptions { Description = "Sunday, December 03, 2023 at 9:00 AM" })),
            Btn("toast-success", "Success", () => toast.Success("Saved")),
            Btn("toast-error", "Error", () => toast.Error("Could not save", new ToastOptions { RichColors = true })),
            Btn("toast-action", "With action", () => toast.Show("Message archived", new ToastOptions
            {
                Persistent = true,
                Action = new ToastAction("Undo", () => undone.Value++),
            })),
            Btn("toast-loading", "Loading", () => loading = toast.Loading("Uploading…")),
            Btn("toast-finish", "Finish loading", () =>
            {
                if (loading is not null)
                {
                    toast.Success("Uploaded", new ToastOptions { Id = loading });
                }
            }),
            Btn("toast-top", "Top center", () => toast.Info("Up here", new ToastOptions { Position = ToastPosition.TopCenter })),
            Btn("toast-dismiss-all", "Dismiss all", () => toast.Dismiss()),
            Span(Id("toast-undone"), Text(() => undone.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)))));
    }
}
