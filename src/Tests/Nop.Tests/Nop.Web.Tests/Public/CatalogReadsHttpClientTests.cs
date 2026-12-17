using System.Net;
using System.Text;
using AwesomeAssertions;
using Nop.Core.Domain.Catalog;
using Nop.Web.CatalogReads;
using NUnit.Framework;

namespace Nop.Tests.Nop.Web.Tests.Public;

[TestFixture]
public class CatalogReadsHttpClientTests
{
    [Test]
    [TestCase("http://catalog-reads:8080/", "http://catalog-reads:8080/api/catalog/product-tags")]
    [TestCase("http://catalog-reads:8080", "http://catalog-reads:8080/api/catalog/product-tags")]
    [TestCase("http://catalog-reads:8080/v1/", "http://catalog-reads:8080/v1/api/catalog/product-tags")]
    [TestCase("http://catalog-reads:8080/v1", "http://catalog-reads:8080/v1/api/catalog/product-tags")]
    public async Task GetProductTagsAsync_PreservesConfiguredBasePath(string serviceUrl, string expectedPathPrefix)
    {
        var handler = new CapturingHandler("""[{"id":1,"name":"a","seName":"a","productCount":2}]""");
        using var httpClient = new HttpClient(handler);
        var settings = new CatalogSettings { CatalogReadsServiceUrl = serviceUrl };
        var client = new CatalogReadsHttpClient(settings, httpClient);

        var request = new ProductTagReadRequest(
            StoreId: 1,
            RoleIds: new List<int> { 3, 4 },
            IgnoreAcl: false,
            LanguageId: 2,
            Culture: "en-US",
            Limit: 10);

        var items = await client.GetProductTagsAsync(request);

        items.Should().ContainSingle()
            .Which.Id.Should().Be(1);

        handler.RequestUri.Should().NotBeNull();
        handler.RequestUri!.GetLeftPart(UriPartial.Path).Should().Be(expectedPathPrefix);
        handler.RequestUri.Query.Should().Be("?storeId=1&roleIds=3,4&ignoreAcl=false&languageId=2&culture=en-US&limit=10");
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly string _content;

        public CapturingHandler(string content)
        {
            _content = content;
        }

        public Uri RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_content, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }
}
