using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LabSamples.Core;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LabSamples.Tests;

public sealed class SamplesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public SamplesTests(WebApplicationFactory<Program> app) => client = app.CreateClient();

    [Fact]
    public async Task RegistrationReturnsLocationAndNormalizesHistoricalTimestamp()
    {
        var response = await client.PostAsJsonAsync("/samples",
            new { id = "Historical", collectedAt = "1990-01-01T09:30:00+05:30", extra = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sample = await client.GetFromJsonAsync<JsonElement>(response.Headers.Location!);
        Assert.Equal("Historical", sample.GetProperty("id").GetString());
        Assert.Equal("1990-01-01T04:00:00Z", sample.GetProperty("collectedAt").GetString());
        Assert.Equal("Registered", sample.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, sample.GetProperty("receivedAt").ValueKind);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("""{"id":"bad id","collectedAt":"2026-01-01T00:00:00Z"}""")]
    [InlineData("""{"id":"valid","collectedAt":"2026-01-01T00:00:00"}""")]
    [InlineData("""{"id":"valid","collectedAt":"2026-02-31T00:00:00Z"}""")]
    public async Task InvalidRegistrationReturnsValidationProblem(string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        var problem = await AssertProblem(await client.PostAsync("/samples", content), HttpStatusCode.BadRequest);
        Assert.NotEmpty(problem.GetProperty("errors").EnumerateObject());
    }

    [Fact]
    public async Task UnsupportedContentReturnsProblem()
    {
        using var content = new StringContent("plain text");
        await AssertProblem(await client.PostAsync("/samples", content), HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task DuplicatePreservesOriginalAndIdsAreCaseSensitive()
    {
        Assert.Equal(HttpStatusCode.Created, (await Register("Duplicate")).StatusCode);
        await AssertProblem(await Register("Duplicate", "2026-01-02T00:00:00Z"), HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Created, (await Register("duplicate")).StatusCode);

        var sample = await client.GetFromJsonAsync<JsonElement>("/samples/Duplicate");
        Assert.Equal("2026-01-01T00:00:00Z", sample.GetProperty("collectedAt").GetString());
    }

    [Fact]
    public async Task ConcurrentRegistrationCreatesOneSample()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Register("Concurrent")));
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
    }

    [Fact]
    public async Task ConcurrentReceiptAndLookupReturnSameTimestamp()
    {
        Assert.Equal(HttpStatusCode.Created, (await Register("Receipt")).StatusCode);
        var receipts = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            var response = await client.PostAsync("/samples/Receipt/receive", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }));

        var timestamp = receipts[0].GetProperty("receivedAt").GetString();
        Assert.EndsWith("Z", timestamp);
        Assert.All(receipts, sample =>
        {
            Assert.Equal("Received", sample.GetProperty("status").GetString());
            Assert.Equal(timestamp, sample.GetProperty("receivedAt").GetString());
        });
        var stored = await client.GetFromJsonAsync<JsonElement>("/samples/Receipt");
        Assert.Equal(timestamp, stored.GetProperty("receivedAt").GetString());
    }

    [Theory]
    [InlineData("missing", HttpStatusCode.NotFound)]
    [InlineData("bad%20id", HttpStatusCode.BadRequest)]
    public async Task LookupAndReceiptReturnProblems(string id, HttpStatusCode expected)
    {
        await AssertProblem(await client.GetAsync($"/samples/{id}"), expected);
        await AssertProblem(await client.PostAsync($"/samples/{id}/receive", null), expected);
    }

    [Fact]
    public async Task OpenApiDescribesExpectedResponses()
    {
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        AssertResponses(paths, "/samples", "post", "201", "400", "409", "415");
        AssertResponses(paths, "/samples/{id}", "get", "200", "400", "404");
        AssertResponses(paths, "/samples/{id}/receive", "post", "200", "400", "404");
    }

    [Fact]
    public void ReceiptUsesInjectedClockOnlyOnFirstReceipt()
    {
        var clock = new TestClock { Now = DateTimeOffset.Parse("2026-02-01T00:00:00Z") };
        var service = new SampleService(clock);
        service.Register("Sample", clock.Now.AddDays(-1));

        var received = service.Receive("Sample");
        Assert.NotNull(received);
        Assert.Equal(SampleStatus.Received, received.Status);
        Assert.Equal(clock.Now, received.ReceivedAt);
        clock.Now = clock.Now.AddHours(1);
        Assert.Equal(received, service.Receive("Sample"));
    }

    private Task<HttpResponseMessage> Register(string id, string collectedAt = "2026-01-01T00:00:00Z") =>
        client.PostAsJsonAsync("/samples", new { id, collectedAt });

    private static async Task<JsonElement> AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, body.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("type").GetString()));
        return body;
    }

    private static void AssertResponses(JsonElement paths, string path, string method, params string[] codes)
    {
        var responses = paths.GetProperty(path).GetProperty(method).GetProperty("responses");
        Assert.All(codes, code => Assert.True(responses.TryGetProperty(code, out _), $"Missing {method} {path} {code}"));
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
