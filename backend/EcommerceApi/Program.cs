using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI (minimal)
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// ✅ Health
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// =====================
// ✅ In-memory Product store
// =====================
var store = new ProductStore();

// =====================
// ✅ Simple Bearer Auth (for regression tests)
// =====================
const string VALID_TOKEN = "test-token";
const string TEST_RESET_KEY = "reset-key";

static bool IsAuthorized(HttpRequest req)
{
    if (!req.Headers.TryGetValue("Authorization", out var auth)) return false;

    var v = auth.ToString();
    if (!v.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return false;

    var token = v.Substring("Bearer ".Length).Trim();
    return token == VALID_TOKEN;
}

// ✅ Test-only reset (secured by headers) - works in ANY environment
app.MapPost("/__test/reset", (HttpRequest req) =>
{
    if (!IsAuthorized(req)) return Results.Unauthorized();

    if (!req.Headers.TryGetValue("X-Test-Key", out var key) || key.ToString() != TEST_RESET_KEY)
        return Results.Forbid();

    store.Reset();
    return Results.Ok(new { status = "reset" });
});

// Group: /api/products
var products = app.MapGroup("/api/products");

// ✅ Require Bearer token for ALL /api/products endpoints
products.AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;

    if (!IsAuthorized(http.Request))
        return Results.Unauthorized();

    return await next(context);
});

// GET /api/products
products.MapGet("/", () => Results.Ok(store.GetAll()));

// GET /api/products/{id}
products.MapGet("/{id:int}", (int id) =>
{
    var p = store.GetById(id);
    return p is null
        ? Results.NotFound(new { message = "Product not found" })
        : Results.Ok(p);
});

// POST /api/products
products.MapPost("/", (CreateProductRequest req) =>
{
    var err = Validate(req.Name, req.Price);
    if (err is not null) return Results.BadRequest(new { message = err });

    var name = req.Name.Trim();

    // ✅ Duplicate name -> 409
    if (store.NameExists(name))
        return Results.Conflict(new { message = "Name already exists" });

    var created = store.Create(name, req.Price);
    return Results.Created($"/api/products/{created.Id}", created);
});

// PUT /api/products/{id}
products.MapPut("/{id:int}", (int id, UpdateProductRequest req) =>
{
    var err = Validate(req.Name, req.Price);
    if (err is not null) return Results.BadRequest(new { message = err });

    var name = req.Name.Trim();

    // ✅ Duplicate name (exclude itself) -> 409
    if (store.NameExists(name, excludeId: id))
        return Results.Conflict(new { message = "Name already exists" });

    var updated = store.Update(id, name, req.Price);
    return updated is null
        ? Results.NotFound(new { message = "Product not found" })
        : Results.Ok(updated);
});

// DELETE /api/products/{id}
products.MapDelete("/{id:int}", (int id) =>
{
    var ok = store.Delete(id);
    return ok
        ? Results.NoContent()
        : Results.NotFound(new { message = "Product not found" });
});

app.Run();

static string? Validate(string? name, decimal price)
{
    if (string.IsNullOrWhiteSpace(name)) return "Name is required";

    var n = name.Trim();
    if (n.Length < 2) return "Name must be at least 2 characters";
    if (n.Length > 100) return "Name must be at most 100 characters";

    // ✅ Boundary: min 0.01
    if (price < 0.01m) return "Price must be >= 0.01";
    if (price > 1_000_000m) return "Price is too large";

    return null;
}

// DTOs
record CreateProductRequest(string Name, decimal Price);
record UpdateProductRequest(string Name, decimal Price);

// Model
record Product(int Id, string Name, decimal Price);

// Simple store (thread-safe)
sealed class ProductStore
{
    private readonly ConcurrentDictionary<int, Product> _db = new();
    private int _seq = 0;

    public IEnumerable<Product> GetAll() => _db.Values.OrderBy(x => x.Id);

    public Product? GetById(int id) => _db.TryGetValue(id, out var p) ? p : null;

    public bool NameExists(string name, int? excludeId = null)
    {
        var key = name.Trim();
        return _db.Values.Any(p =>
            (excludeId is null || p.Id != excludeId.Value) &&
            string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase)
        );
    }

    public Product Create(string name, decimal price)
    {
        var id = Interlocked.Increment(ref _seq);
        var p = new Product(id, name, price);
        _db[id] = p;
        return p;
    }

    public Product? Update(int id, string name, decimal price)
    {
        if (!_db.ContainsKey(id)) return null;
        var p = new Product(id, name, price);
        _db[id] = p;
        return p;
    }

    public bool Delete(int id) => _db.TryRemove(id, out _);

    public void Reset()
    {
        _db.Clear();
        _seq = 0;
    }
}

// ✅ cực quan trọng cho WebApplicationFactory (integration test)
public partial class Program { }