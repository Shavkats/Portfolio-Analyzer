using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace PortfolioClient.Components;

/// <summary>
/// Razor reserves &lt;text&gt; as a pseudo-tag for switching to markup inside code blocks
/// (@for, @foreach, ...) and rejects attributes on it (error RZ1023), which collides with
/// the SVG &lt;text&gt; element. Emitting the element through RenderTreeBuilder avoids the
/// Razor parser entirely. The browser-side renderer puts an element created under an
/// &lt;svg&gt; parent into the SVG namespace automatically, so it renders as real SVG text.
/// </summary>
public static class SvgHelpers
{
    public static RenderFragment Text(double x, double y, string content, int fontSize, string fill, string anchor) =>
        builder =>
        {
            builder.OpenElement(0, "text");
            builder.AddAttribute(1, "x", x.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(2, "y", y.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(3, "font-size", fontSize.ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(4, "fill", fill);
            builder.AddAttribute(5, "text-anchor", anchor);
            builder.AddContent(6, content);
            builder.CloseElement();
        };
}
