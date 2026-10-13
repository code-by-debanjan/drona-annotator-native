using System.Text;
using Drona.Core.Domain.Images;
using Xunit;

namespace Drona.Core.Tests.Domain.Images;

// Roadmap Scenario 36: an SVG is untrusted input and is scanned before any parser sees it.
public class SvgSafetyTests
{
    private static string? Check(string svg) => SvgSafety.FindProblem(Encoding.UTF8.GetBytes(svg));

    private const string Header = "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"10\" height=\"10\">";

    // contract: C-IMG-6
    [Fact]
    public void A_plain_vector_drawing_is_safe()
    {
        Assert.Null(Check(Header + "<defs><linearGradient id=\"g\"><stop offset=\"0\" stop-color=\"red\"/></linearGradient></defs><rect width=\"10\" height=\"10\" fill=\"url(#g)\"/></svg>"));
    }

    // contract: C-IMG-6
    [Fact]
    public void Internal_links_and_embedded_images_are_allowed()
    {
        Assert.Null(Check(Header + "<defs><circle id=\"c\" r=\"2\"/></defs><use xlink:href=\"#c\"/><use href=\"#c\"/>"
            + "<image href=\"data:image/png;base64,iVBORw0KGgo=\" width=\"1\" height=\"1\"/>"
            + "<rect fill=\"url('#g')\" style=\"fill:url(#g)\" width=\"1\" height=\"1\"/></svg>"));
    }

    // contract: C-IMG-6
    [Theory]
    [InlineData("<image href=\"http://example.com/a.png\"/>")]
    [InlineData("<image href=\"https://example.com/a.png\"/>")]
    [InlineData("<image xlink:href=\"file:///C:/secret.png\"/>")]
    [InlineData("<image href=\"a.png\"/>")]
    [InlineData("<use xlink:href=\"other.svg#x\"/>")]
    [InlineData("<image href=\"data:text/html;base64,PGh0bWw+\"/>")]
    public void An_external_or_non_image_link_is_rejected(string element)
    {
        Assert.Equal("the SVG refers to an external resource", Check(Header + element + "</svg>"));
    }

    // contract: C-IMG-6
    [Theory]
    [InlineData("<rect style=\"fill:url(http://example.com/x)\"/>")]
    [InlineData("<rect fill=\"url(file:///x)\"/>")]
    [InlineData("<style>@import url(http://example.com/a.css);</style>")]
    [InlineData("<style>rect { fill: url(https://example.com/a.png) }</style>")]
    public void External_css_references_are_rejected(string element)
    {
        Assert.Equal("the SVG refers to an external resource", Check(Header + element + "</svg>"));
    }

    // contract: C-IMG-6
    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<foreignObject width=\"1\" height=\"1\"><div xmlns=\"http://www.w3.org/1999/xhtml\"/></foreignObject>")]
    public void Scripts_and_foreign_objects_are_rejected(string element)
    {
        Assert.Equal("the SVG contains scripts or embedded content that isn't supported", Check(Header + element + "</svg>"));
    }

    // contract: C-IMG-6
    [Fact]
    public void Event_handler_attributes_are_rejected()
    {
        Assert.Equal("the SVG contains scripts that aren't supported", Check(Header + "<rect onclick=\"x()\" width=\"1\" height=\"1\"/></svg>"));
        Assert.Equal("the SVG contains scripts that aren't supported", Check("<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"x()\"/>"));
    }

    // contract: C-IMG-6
    [Fact]
    public void A_doctype_is_rejected_even_without_an_entity()
    {
        Assert.Equal("the SVG contains a DOCTYPE, which isn't supported",
            Check("<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\" \"http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd\"><svg xmlns=\"http://www.w3.org/2000/svg\"/>"));
        Assert.Equal("the SVG contains a DOCTYPE, which isn't supported",
            Check("<!DOCTYPE svg [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><svg xmlns=\"http://www.w3.org/2000/svg\">&x;</svg>"));
    }

    // contract: C-IMG-6
    [Fact]
    public void A_stylesheet_processing_instruction_is_rejected()
    {
        Assert.Equal("the SVG refers to an external style sheet",
            Check("<?xml-stylesheet href=\"http://example.com/a.css\"?><svg xmlns=\"http://www.w3.org/2000/svg\"/>"));
    }

    [Fact]
    public void Non_svg_and_malformed_documents_are_rejected()
    {
        Assert.Equal("the file is not an SVG image", Check("<html xmlns=\"http://www.w3.org/1999/xhtml\"/>"));
        Assert.Equal("the file is not a valid SVG", Check("this is not xml"));
        Assert.Equal("the file is not a valid SVG", Check("<svg><rect></svg>"));
        Assert.Equal("the file is not a valid SVG", Check(string.Empty));
    }
}
