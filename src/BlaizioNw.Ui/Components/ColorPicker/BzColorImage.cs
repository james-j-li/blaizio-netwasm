// Port of Blaizio.Ui/Components/ColorPicker/BzColorImage.razor: the picker's Image surface. The
// browser half is upstream's ts/imageFill.ts, unchanged.
//
// Changed for NetWasm: Export / ExportChanged become OnExportChange (a callback, produced only when
// set); the reset and rotate buttons carry their names as aria-label and title instead of a tooltip
// (a touch screen has no hover), and grow to 44px on a coarse pointer. Nothing is fetched: the
// picture is a file the user chose or dropped, read in the browser as an object URL, unless the app
// itself hands in a Value or an Image whose source is a URL.
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetWasm.UI;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace BlaizioNw.Ui;

/// <summary>
/// The image surface of a <see cref="BzColorPicker"/> (<see cref="ColorPickerMode.Image"/>): choose a
/// picture (a click, a tap or a drop on the frame, or Enter on it), decide how it lays into its box,
/// rotate it, and grade it with seven tone sliders. The picker's Value becomes the CSS paint for the
/// picture; its <c>Image</c> holds the grade, and <see cref="ImageFillValue.ToFilterCss"/> the filter
/// that goes with the paint.
/// </summary>
public sealed class BzColorImage : Component
{
    /// <summary>Prompt on the empty frame. Defaults to "Drop an image or click to choose".</summary>
    public string ChooseLabel { get; set; } = "Drop an image or click to choose";

    /// <summary>Accessible name for the rotate button. Defaults to "Rotate image".</summary>
    public string RotateAriaLabel { get; set; } = "Rotate image";

    /// <summary>Accessible name for the reset button. Defaults to "Reset adjustments".</summary>
    public string ResetAriaLabel { get; set; } = "Reset adjustments";

    /// <summary>Accessible name for the fit dropdown. Defaults to "Image fit".</summary>
    public string FitAriaLabel { get; set; } = "Image fit";

    /// <summary>
    /// The edited picture as a <c>data:</c> URL, rotation and the tone grade baked into the pixels:
    /// ready to save or upload. Produced only while this is set (baking re-encodes the bitmap), after
    /// the edits settle (<see cref="ExportDelayMs"/>). An untouched image comes back in its original
    /// encoding, a graded one as PNG; <see langword="null"/> without an image, or for a cross-origin
    /// source whose pixels cannot be read.
    /// </summary>
    public Action<string?>? OnExportChange { get; set; }

    /// <summary>How long the edits must settle before the export is baked, in milliseconds. Defaults to 300.</summary>
    public int ExportDelayMs { get; set; } = 300;

    private const string RootClasses = "bz-color-image flex flex-col";

    private const string FrameClasses = "bz-color-image-frame overflow-hidden";

    private const string PreviewClasses = "bz-color-image-preview size-full";

    private const string ChooseClasses = "bz-color-image-choose flex flex-col items-center gap-1.5";

    private const string FitTriggerClasses = "bz-color-image-fit h-7 w-auto gap-1 border-0 bg-transparent px-1 shadow-none pointer-coarse:h-11";

    private const string IconButtonClasses =
        "bz-color-image-button flex shrink-0 cursor-pointer items-center justify-center outline-none " +
        "transition-colors focus-visible:ring-[3px] focus-visible:ring-ring " +
        "disabled:pointer-events-none disabled:opacity-40 pointer-coarse:size-11";

    private const string AdjustmentsClasses =
        "bz-color-image-adjustments grid grid-cols-[auto_1fr] items-center gap-x-3 gap-y-2.5 pointer-coarse:gap-y-4";

    private const string AdjustmentLabelClasses = "bz-color-image-label text-sm font-medium";

    /// <summary>One tone control: its label and how it reads and writes its slot on the model.</summary>
    private sealed record Adjustment(string Label, Func<ImageFillValue, double> Read, Func<ImageFillValue, double, ImageFillValue> Write);

    private static readonly Adjustment[] Adjustments =
    [
        new("Exposure", image => image.Exposure, (image, v) => image with { Exposure = v }),
        new("Contrast", image => image.Contrast, (image, v) => image with { Contrast = v }),
        new("Saturation", image => image.Saturation, (image, v) => image with { Saturation = v }),
        new("Temperature", image => image.Temperature, (image, v) => image with { Temperature = v }),
        new("Tint", image => image.Tint, (image, v) => image with { Tint = v }),
        new("Highlights", image => image.Highlights, (image, v) => image with { Highlights = v }),
        new("Shadows", image => image.Shadows, (image, v) => image with { Shadows = v }),
    ];

    protected override Node Build()
    {
        var ctx = ColorPickerContext.Current;
        var scripts = BzScripts.Current;
        var filterId = UseId("bz-color-image-filter");
        var (chooseLabel, rotateLabel, resetLabel, fitLabel) = (ChooseLabel, RotateAriaLabel, ResetAriaLabel, FitAriaLabel);
        var onExport = OnExportChange;
        var exportDelay = ExportDelayMs;
        CancellationTokenSource? exportDebounce = null;

        var image = new Computed<ImageFillValue>(() => ctx.Image);
        var hasImage = new Computed<bool>(() => image.Value.HasImage);
        var disabled = new Prop<bool>(() => ctx.Disabled || !hasImage.Value);

        // The decoding surface: off-screen, never shown. The script needs a real <img> to read the
        // bitmap's size and to redraw it when rotating.
        var img = El("img", Attr("alt", ""), Attr("aria-hidden", "true"), Class("pointer-events-none absolute size-0 opacity-0"));

        // Every write stamps the filter id, so a caller keeping Image gets a ToFilterCss() that
        // resolves against the <filter> below without having to know this instance's id.
        void Write(ImageFillValue next)
        {
            ctx.SetImage(next with { FilterId = filterId });
            ScheduleExport();
        }

        // Nothing is baked unless someone listens: it redraws the whole bitmap through the filter and
        // re-encodes it, far too much per slider tick, so it waits for the edits to settle.
        void ScheduleExport()
        {
            if (onExport is null) return;
            exportDebounce?.Cancel();
            var cts = exportDebounce = new CancellationTokenSource();
            _ = ExportAsync(cts.Token);
        }

        async Task ExportAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(exportDelay, token).ConfigureAwait(false);
                var current = ctx.Image;
                string? exported = null;
                if (current.HasImage)
                {
                    var result = await scripts.CallAsync("imageFill", "exportImage", new BzArgs().Element(img).String(current.ToFilterCss())).ConfigureAwait(false);
                    exported = result.AsString();
                }
                if (!token.IsCancellationRequested) onExport!(exported);
            }
            catch (OperationCanceledException)
            {
                // Superseded by a newer edit, or the surface went away.
            }
        }

        Element? zoneHost = null;

        async Task LoadAsync()
        {
            if (ctx.Disabled || zoneHost is null) return;
            var src = (await scripts.CallAsync("imageFill", "loadImage", new BzArgs().Element(zoneHost).Element(img)).ConfigureAwait(false)).AsString();
            if (src is not null) Scheduler.Batch(() => Write(ctx.Image with { Src = src }));
        }

        async Task RotateAsync()
        {
            if (ctx.Disabled || !ctx.Image.HasImage) return;
            var src = (await scripts.CallAsync("imageFill", "rotateImage", new BzArgs().Element(img)).ConfigureAwait(false)).AsString();
            if (src is not null) Scheduler.Batch(() => Write(ctx.Image with { Src = src }));
        }

        // Re-entered with a picture already in the model: hand the decoder its bitmap, or rotating
        // would have nothing to redraw.
        OnMount(() =>
        {
            var current = ctx.Image;
            if (current.HasImage) scripts.Call("imageFill", "showImage", new BzArgs().Element(img).String(current.Src));
        });
        // The picture's object URL is deliberately not revoked here: the picker's Value and Image
        // still carry it after this surface goes away (another tab of the picker, a closed popover).
        OnCleanup(() => exportDebounce?.Cancel());

        // The dropzone is the frame, so a drop lands anywhere on it: over the empty prompt or over a
        // picture already in place, which is how one is replaced. Its own input is stretched
        // invisibly over the top, so a click, a tap and the keyboard (Tab, then Enter or Space) all
        // open the file chooser.
        var zone = new BzAttachmentDropzone
        {
            Multiple = false,
            Accept = "image/*",
            Disabled = ctx.Disabled,
            AriaLabel = chooseLabel,
            OnFilesAccepted = files => { _ = LoadAsync(); },
            Attributes =
            [
                Class(FrameClasses),
                Attr("data-slot", "color-image-frame"),
                Attr("data-filled", () => hasImage.Value ? "" : null),
                // The empty frame gets the transparency checkerboard the alpha slider paints on.
                Attr("style", () => hasImage.Value ? null : "background-image:" + ColorPaint.Checkerboard + ";background-size:16px 16px"),
            ],
            ChildContent = new Slot(() => When(() => hasImage.Value,
                // A painted div, not an <img>: only a background can tile, and painting the emitted
                // value means the preview cannot drift from what Value hands out.
                () => Div(Attr("data-slot", "color-image-preview"), Class(PreviewClasses),
                    Style(() => "background:" + image.Value.ToCss() + ";filter:" + image.Value.ToFilterCss())),
                () => Span(Attr("data-slot", "color-image-choose"), Class(ChooseClasses),
                    new BzIcon { Icon = BzGlyphs.Photo, Attributes = [Class("size-5")] },
                    chooseLabel))),
        };
        zoneHost = Div(zone);

        var fit = ColorPaint.Mirror<string?>(() => image.Value.Fit.ToString());

        Node FitSelect(bool off) =>
            new BzSelect
            {
                Value = fit,
                OnValueChange = v =>
                {
                    if (ColorPickerLabels.ImageFits.FirstOrDefault(f => f.ToString() == v) is var chosen && chosen.ToString() == v)
                    {
                        Write(ctx.Image with { Fit = chosen });
                    }
                },
                Disabled = off,
                ChildContent = new Slot(() => new Content[]
                {
                    new BzSelectTrigger
                    {
                        Size = SelectTriggerSize.Sm,
                        AriaLabel = fitLabel,
                        Attributes = [Class(FitTriggerClasses)],
                        ChildContent = new Slot(() => new BzSelectValue()),
                    },
                    // Item-aligned: the open list covers the trigger, keeping the chosen fit under the pointer.
                    new BzSelectContent
                    {
                        Position = SelectPosition.ItemAligned,
                        ChildContent = new Slot(() => ColorPickerLabels.ImageFits
                            .Select(f => (Content)new BzSelectItem { Value = f.ToString(), ChildContent = new Slot(() => f.Label()) })
                            .ToArray()),
                    },
                }),
            }.Render();

        return Div(
            Attr("data-slot", "color-image"),
            Primitive.Splat(Attributes, RootClasses),
            zoneHost,
            img,
            Div(Class("flex items-center justify-between gap-2"),
                // BzSelect reads Disabled once, so the select is built again when a picture arrives or leaves.
                When(() => disabled.Value, () => FitSelect(true), () => FitSelect(false)),
                Div(Class("flex items-center gap-1"),
                    IconButton("color-image-reset", resetLabel, BzGlyphs.Refresh, disabled, () => Write(ctx.Image.Reset())),
                    IconButton("color-image-rotate", rotateLabel, BzGlyphs.RotateClockwise, disabled, () => _ = RotateAsync()))),
            Div(Attr("data-slot", "color-image-adjustments"), Class(AdjustmentsClasses),
                Spread(Adjustments.SelectMany(adjustment => new Content[]
                {
                    El("label", Class(AdjustmentLabelClasses), adjustment.Label),
                    new BzSlider
                    {
                        Value = ColorPaint.Mirror(() => Math.Round(adjustment.Read(image.Value) * 100)),
                        OnValueChange = value => Write(adjustment.Write(ctx.Image, Math.Max(-100, Math.Min(100, value)) / 100.0)),
                        Min = -100,
                        Max = 100,
                        Step = 1,
                        Disabled = disabled,
                        AriaLabel = adjustment.Label,
                    },
                }).ToArray())),
            // The four adjustments CSS has no function for, referenced by id from both the preview
            // and the filter the caller gets.
            When(() => image.Value.NeedsSvgFilter, () => SvgEl("svg",
                Attr("width", "0"), Attr("height", "0"), Attr("aria-hidden", "true"), Attr("focusable", "false"), Class("absolute"),
                SvgEl("filter", Attr("id", filterId), Attr("color-interpolation-filters", "sRGB"),
                    SvgEl("feColorMatrix", Attr("type", "matrix"), Attr("values", () => image.Value.ColorMatrix())),
                    SvgEl("feComponentTransfer",
                        SvgEl("feFuncR", Attr("type", "table"), Attr("tableValues", () => image.Value.ToneTable())),
                        SvgEl("feFuncG", Attr("type", "table"), Attr("tableValues", () => image.Value.ToneTable())),
                        SvgEl("feFuncB", Attr("type", "table"), Attr("tableValues", () => image.Value.ToneTable())))))));
    }

    private static Node IconButton(string slot, string label, Icon icon, Prop<bool> disabled, Action onClick) =>
        Button(
            Attr("type", "button"),
            Attr("aria-label", label),
            Attr("title", label),
            Attr("data-slot", slot),
            Attr("disabled", () => disabled.Value ? "" : null),
            Class(IconButtonClasses),
            Html.OnClick(onClick),
            new BzIcon { Icon = icon, Attributes = [Class("size-4")] });
}
