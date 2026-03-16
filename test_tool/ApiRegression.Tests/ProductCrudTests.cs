using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace ApiRegression.Tests;

public class ProductCrudTests : IClassFixture<TestAppFactory>
{
    private readonly HttpClient _http;

    private const string ValidToken = "test-token";
    private const string ResetKey = "reset-key";

    public ProductCrudTests(TestAppFactory factory)
    {
        _http = factory.CreateClient();
    }

    private static void SetAuth(HttpClient http, string mode)
    {
        // mode: "valid" | "missing" | "invalid"
        if (mode == "missing")
        {
            http.DefaultRequestHeaders.Authorization = null;
            return;
        }

        if (mode == "invalid")
        {
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "wrong-token");
            return;
        }

        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", ValidToken);
    }

    private async Task ResetAsync()
    {
        // Reset endpoint now requires:
        // - Authorization: Bearer test-token
        // - X-Test-Key: reset-key
        SetAuth(_http, "valid");

        using var req = new HttpRequestMessage(HttpMethod.Post, "/__test/reset");
        req.Headers.Add("X-Test-Key", ResetKey);

        var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();
    }

    private async Task<int> SeedCreateAsync(string name, decimal price)
    {
        SetAuth(_http, "valid");
        var res = await _http.PostAsJsonAsync("/api/products", new { name, price });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetInt32();
    }

    // ---------------------------
    // ✅ 33 test cases (data-driven)
    // ---------------------------
    public static IEnumerable<object[]> Cases()
    {
        // Fields: tcId, method, url, authMode, bodyJsonOrNull, seedKind, expectedStatus

        // ---- Auth (2) ----
        yield return Row("TC01", "POST", "/api/products", "missing", """{"name":"Book","price":100}""", "none", HttpStatusCode.Unauthorized);
        yield return Row("TC02", "POST", "/api/products", "invalid", """{"name":"Book","price":100}""", "none", HttpStatusCode.Unauthorized);

        // ---- Name validation ----
        yield return Row("TC03", "POST", "/api/products", "valid", """{"name":"","price":100}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC04", "POST", "/api/products", "valid", """{"name":"   ","price":100}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC05", "POST", "/api/products", "valid", """{"name":"A","price":100}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC06", "POST", "/api/products", "valid", """{"name":"AB","price":100}""", "none", HttpStatusCode.Created);
        yield return Row("TC07", "POST", "/api/products", "valid", $$"""{"name":"{{new string('A', 100)}}","price":100}""", "none", HttpStatusCode.Created);
        yield return Row("TC08", "POST", "/api/products", "valid", $$"""{"name":"{{new string('A', 101)}}","price":100}""", "none", HttpStatusCode.BadRequest);

        // ---- Price validation ----
        yield return Row("TC09", "POST", "/api/products", "valid", """{"name":"Pen","price":0}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC10", "POST", "/api/products", "valid", """{"name":"Pen","price":0.009}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC11", "POST", "/api/products", "valid", """{"name":"Pen","price":0.01}""", "none", HttpStatusCode.Created);
        yield return Row("TC12", "POST", "/api/products", "valid", """{"name":"Pen","price":1000000}""", "none", HttpStatusCode.Created);
        yield return Row("TC13", "POST", "/api/products", "valid", """{"name":"Pen","price":1000000.01}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC14", "POST", "/api/products", "valid", """{"name":"Pen","price":-1}""", "none", HttpStatusCode.BadRequest);

        // ---- Binding / missing fields ----
        yield return Row("TC15", "POST", "/api/products", "valid", """{}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC16", "POST", "/api/products", "valid", """{"price":100}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC17", "POST", "/api/products", "valid", """{"name":"Book"}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC18", "POST", "/api/products", "valid", """{"name":123,"price":100}""", "none", HttpStatusCode.BadRequest);
        yield return Row("TC19", "POST", "/api/products", "valid", """{"name":"Book","price":"abc"}""", "none", HttpStatusCode.BadRequest);

        // ---- Duplicate ----
        yield return Row("TC20", "POST", "/api/products", "valid", """{"name":"Book","price":100}""", "seed:Book", HttpStatusCode.Conflict);
        yield return Row("TC21", "POST", "/api/products", "valid", """{"name":"BOOK","price":200}""", "seed:book", HttpStatusCode.Conflict);
        yield return Row("TC22", "POST", "/api/products", "valid", """{"name":"  Book  ","price":300}""", "seed:Book", HttpStatusCode.Conflict);

        // ---- Normal valid creates ----
        yield return Row("TC23", "POST", "/api/products", "valid", """{"name":"Notebook","price":999}""", "none", HttpStatusCode.Created);
        yield return Row("TC24", "POST", "/api/products", "valid", """{"name":"Chair","price":250000}""", "none", HttpStatusCode.Created);
        yield return Row("TC25", "POST", "/api/products", "valid", """{"name":"Table","price":700000}""", "none", HttpStatusCode.Created);
        yield return Row("TC26", "POST", "/api/products", "valid", """{"name":"Lamp","price":150000}""", "none", HttpStatusCode.Created);
        yield return Row("TC27", "POST", "/api/products", "valid", """{"name":"Mouse","price":120000}""", "none", HttpStatusCode.Created);
        yield return Row("TC28", "POST", "/api/products", "valid", """{"name":"Keyboard","price":350000}""", "none", HttpStatusCode.Created);

        // ---- CRUD notfound ----
        yield return Row("TC29", "GET", "/api/products/999999", "valid", null, "none", HttpStatusCode.NotFound);
        yield return Row("TC30", "PUT", "/api/products/999999", "valid", """{"name":"AB","price":100}""", "none", HttpStatusCode.NotFound);
        yield return Row("TC31", "DELETE", "/api/products/999999", "valid", null, "none", HttpStatusCode.NotFound);

        // ---- PUT rules ----
        yield return Row("TC32", "PUT", "/api/products/{seedId}", "valid", """{"name":"Book","price":150}""", "seedId:Book", HttpStatusCode.OK);
        yield return Row("TC33", "PUT", "/api/products/{seedId}", "valid", """{"name":"Pen","price":150}""", "seedIdPair:Book,Pen", HttpStatusCode.Conflict);
        yield return Row("TC34", "PUT", "/api/products/999999", "valid", """{"name":"Pen","price":150}""", "seed:Pen", HttpStatusCode.NotFound);
        static object[] Row(string tcId, string method, string url, string authMode, string? body, string seed, HttpStatusCode expected)
            => new object[] { tcId, method, url, authMode, body, seed, expected };
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Products_Should_Match_Expected(
        string tcId,
        string method,
        string url,
        string authMode,
        string? bodyJson,
        string seed,
        HttpStatusCode expected)
    {
        await ResetAsync();

        // Seed if needed
        if (seed == "seed:Book")
        {
            await SeedCreateAsync("Book", 100);
        }
        else if (seed == "seed:book")
        {
            await SeedCreateAsync("book", 100);
        }

        if (seed == "seedId:Book")
        {
            var id = await SeedCreateAsync("Book", 100);
            url = url.Replace("{seedId}", id.ToString());
        }
        else if (seed == "seedIdPair:Book,Pen")
        {
            var bookId = await SeedCreateAsync("Book", 100);
            await SeedCreateAsync("Pen", 200);
            url = url.Replace("{seedId}", bookId.ToString());
        }
        else if (seed == "seed:Pen")
        {
            await SeedCreateAsync("Pen", 200);
        }
        // Apply auth for the ACTUAL request
        SetAuth(_http, authMode);

        HttpResponseMessage res;

        if (method == "GET")
        {
            res = await _http.GetAsync(url);
        }
        else if (method == "DELETE")
        {
            res = await _http.DeleteAsync(url);
        }
        else if (method == "POST")
        {
            HttpContent? content = bodyJson is null
                ? null
                : new StringContent(bodyJson, Encoding.UTF8, "application/json");

            res = await _http.PostAsync(url, content);
        }
        else if (method == "PUT")
        {
            HttpContent? content = bodyJson is null
                ? null
                : new StringContent(bodyJson, Encoding.UTF8, "application/json");

            res = await _http.PutAsync(url, content);
        }
        else
        {
            throw new InvalidOperationException($"Unknown method: {method} ({tcId})");
        }

        Assert.Equal(expected, res.StatusCode);
    }
}