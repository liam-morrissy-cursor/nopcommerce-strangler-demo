using System.Xml;
using AwesomeAssertions;
using Nop.Plugin.Misc.PunchOut.Services;
using NUnit.Framework;

namespace Nop.Tests.Nop.Plugin.Misc.PunchOut.Tests;

[TestFixture]
public class PunchOutXmlBuilderTests
{
    private const string ValidSetupRequestWithDoctype = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE cXML SYSTEM "http://xml.cxml.org/schemas/cXML/1.2.014/cXML.dtd">
        <cXML payloadID="payload-123" timestamp="2024-06-15T12:00:00Z" version="1.2.014">
          <Header>
            <Sender>
              <Credential>
                <Identity>buyer-identity</Identity>
                <SharedSecret>shared-secret</SharedSecret>
              </Credential>
            </Sender>
          </Header>
          <Request>
            <PunchOutSetupRequest>
              <BuyerCookie>cookie-abc</BuyerCookie>
              <BrowserFormPost>
                <URL>https://procurement.example.com/post</URL>
              </BrowserFormPost>
              <Contact>
                <Email>buyer@example.com</Email>
              </Contact>
            </PunchOutSetupRequest>
          </Request>
        </cXML>
        """;

    /// <summary>
    /// Nested-entity ("billion laughs") style payload. With insecure settings this expands to
    /// tens/hundreds of millions of characters; hardened settings must reject it without expanding.
    /// </summary>
    private static string CreateBillionLaughsPayload()
    {
        return """
            <?xml version="1.0"?>
            <!DOCTYPE lolz [
              <!ENTITY lol "lol">
              <!ENTITY lol1 "&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;">
              <!ENTITY lol2 "&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;">
              <!ENTITY lol3 "&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;&lol2;">
              <!ENTITY lol4 "&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;&lol3;">
              <!ENTITY lol5 "&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;&lol4;">
              <!ENTITY lol6 "&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;&lol5;">
              <!ENTITY lol7 "&lol6;&lol6;&lol6;&lol6;&lol6;&lol6;&lol6;&lol6;&lol6;&lol6;">
              <!ENTITY lol8 "&lol7;&lol7;&lol7;&lol7;&lol7;&lol7;&lol7;&lol7;&lol7;&lol7;">
            ]>
            <cXML payloadID="x" timestamp="2024-01-01T00:00:00Z">&lol8;</cXML>
            """;
    }

    [Test]
    public void ParseSetupRequest_ValidCxmlWithDoctype_ParsesSuccessfully()
    {
        var request = PunchOutXmlBuilder.ParseSetupRequest(ValidSetupRequestWithDoctype);

        request.Should().NotBeNull();
        request.PayloadId.Should().Be("payload-123");
        request.Identity.Should().Be("buyer-identity");
        request.SharedSecret.Should().Be("shared-secret");
        request.BuyerCookie.Should().Be("cookie-abc");
        request.BrowserFormPostUrl.Should().Be("https://procurement.example.com/post");
        request.Contact.Should().Be("buyer@example.com");
    }

    [Test]
    public void ParseSetupRequest_BillionLaughsPayload_ThrowsWithoutExpanding()
    {
        var payload = CreateBillionLaughsPayload();

        var act = () => PunchOutXmlBuilder.ParseSetupRequest(payload);

        act.Should().Throw<XmlException>();
    }
}
