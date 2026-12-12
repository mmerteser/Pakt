using System.ComponentModel;
using System.Text.Json;

using ModelContextProtocol.Server;

namespace Pakt.Mcp.Resources;

[McpServerResourceType]
public sealed class SampleBoxResources
{
    public const string Uri = "pakt://boxes/samples";

    [McpServerResource(UriTemplate = Uri, Name = "sample_boxes", Title = Texts.SampleBoxesTitle, MimeType = "application/json")]
    [Description("Example box sizes (labelled as samples, not a real manufacturer's range) in the same shape as the boxes " +
        "parameter of pack_order and compare_boxes, so they can be passed straight in. Sizes in mm, weights in g.")]
    public static string Get() => JsonSerializer.Serialize(
        new SampleBoxDocument(Texts.SampleBoxesNote, SampleBoxes.All),
        Json.Options.GetTypeInfo(typeof(SampleBoxDocument)));

    internal sealed record SampleBoxDocument(string Note, IReadOnlyList<BoxInput> Boxes);
}
