using BlaizioNw;
using BlaizioNw.Ui;
using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using static NetWasm.UI.Html;

namespace BlaizioNw.Tests;

public class QrCodeTests
{
    [Fact]
    public void A_qr_code_draws_a_labelled_svg_and_reports_a_value_too_long()
    {
        using (var r = TestRenderer.Render(new BzQrCode { Value = "hello", Label = "Link" }))
        {
            Assert.Equal("Link", r.Find("svg").GetAttribute("aria-label"));
            Assert.Equal(2, r.FindAll("svg path").Count);
        }
        using var r2 = TestRenderer.Render(new BzQrCode { Value = new string('x', 5000) });
        Assert.Equal("Value too long for a QR code", r2.Find("[role=img]").Text);
    }
}
