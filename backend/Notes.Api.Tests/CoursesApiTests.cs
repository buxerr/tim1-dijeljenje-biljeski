using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Notes.Api.Courses;
using Notes.Api.Data;

namespace Notes.Api.Tests;

// Integracijski testovi: stvarne HTTP rute iz CourseControllera kroz
// WebApplicationFactory, stvarni Facade, EF repozitorij i zasebna privremena
// SQLite datoteka za svaki test. Ništa nije mockirano.
public sealed class CoursesApiTests : IDisposable
{
    private readonly CoursesApiFactory _factory = new();
    private readonly HttpClient _client;

    public CoursesApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed record ErrorResponse(string Message);

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ErrorResponse>(Token))?.Message;

    private async Task<CourseResponse> CreateAsync(string name, string code)
    {
        var response = await _client.PostAsJsonAsync("/api/courses", new { name, code }, Token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CourseResponse>(Token))!;
    }

    private Task<List<CourseResponse>?> GetListAsync(string url) =>
        _client.GetFromJsonAsync<List<CourseResponse>>(url, Token);

    private async Task<List<Course>> ReadDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<NotesDbContext>();
        return await database.Set<Course>().AsNoTracking().OrderBy(course => course.Id).ToListAsync(Token);
    }

    // ---------- GET /api/courses ----------

    [Fact]
    public async Task GetAll_WithoutCourses_ReturnsEmptyList()
    {
        var courses = await GetListAsync("/api/courses");

        Assert.NotNull(courses);
        Assert.Empty(courses);
    }

    [Fact]
    public async Task GetAll_ReturnsCoursesSortedByName()
    {
        await CreateAsync("Programsko inženjerstvo", "PI");
        await CreateAsync("Baze podataka", "BP");

        var courses = await GetListAsync("/api/courses");

        Assert.Equal(new[] { "Baze podataka", "Programsko inženjerstvo" }, courses!.Select(course => course.Name));
    }

    // ---------- POST /api/courses ----------

    [Fact]
    public async Task Create_ValidCourse_Returns201WithLocationAndSavesNormalizedValues()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/courses",
            new { name = "  Programsko inženjerstvo ", code = " pi-101 " },
            Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<CourseResponse>(Token))!;
        Assert.True(created.Id > 0);
        Assert.Equal(("Programsko inženjerstvo", "PI-101"), (created.Name, created.Code));
        Assert.Equal($"/api/courses/{created.Id}", response.Headers.Location?.AbsolutePath);

        var stored = Assert.Single(await ReadDatabaseAsync());
        Assert.Equal((created.Id, "Programsko inženjerstvo", "PI-101"), (stored.Id, stored.Name, stored.Code));
    }

    [Fact]
    public async Task Create_LocationHeaderPointsToTheNewCourse()
    {
        var response = await _client.PostAsJsonAsync("/api/courses", new { name = "Baze podataka", code = "BP" }, Token);

        var course = await _client.GetFromJsonAsync<CourseResponse>(response.Headers.Location, Token);

        Assert.Equal("Baze podataka", course!.Name);
    }

    [Theory]
    [InlineData(null, "PI")]
    [InlineData("", "PI")]
    [InlineData("   ", "PI")]
    [InlineData("Programsko inženjerstvo", null)]
    [InlineData("Programsko inženjerstvo", "")]
    public async Task Create_MissingNameOrCode_Returns400AndSavesNothing(string? name, string? code)
    {
        var response = await _client.PostAsJsonAsync("/api/courses", new { name, code }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unesi naziv i oznaku predmeta.", await ReadMessageAsync(response));
        Assert.Empty(await ReadDatabaseAsync());
    }

    [Fact]
    public async Task Create_NameAndCodeAtMaximumLength_Returns201()
    {
        await CreateAsync(new string('a', CourseInputValidator.MaxNameLength), new string('B', CourseInputValidator.MaxCodeLength));

        Assert.Single(await ReadDatabaseAsync());
    }

    [Fact]
    public async Task Create_TooLongName_Returns400AndSavesNothing()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/courses",
            new { name = new string('a', CourseInputValidator.MaxNameLength + 1), code = "PI" },
            Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Naziv predmeta može imati najviše 120 znakova.", await ReadMessageAsync(response));
        Assert.Empty(await ReadDatabaseAsync());
    }

    [Fact]
    public async Task Create_TooLongCode_Returns400AndSavesNothing()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/courses",
            new { name = "Programsko inženjerstvo", code = new string('B', CourseInputValidator.MaxCodeLength + 1) },
            Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Oznaka predmeta može imati najviše 20 znakova.", await ReadMessageAsync(response));
        Assert.Empty(await ReadDatabaseAsync());
    }

    // ---------- GET /api/courses/{id} ----------

    [Fact]
    public async Task GetById_ExistingCourse_ReturnsCourse()
    {
        var created = await CreateAsync("Baze podataka", "BP");

        var course = await _client.GetFromJsonAsync<CourseResponse>($"/api/courses/{created.Id}", Token);

        Assert.Equal(created, course);
    }

    [Fact]
    public async Task GetById_MissingCourse_Returns404WithMessage()
    {
        var response = await _client.GetAsync("/api/courses/999", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predmet nije pronađen.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task GetById_NonNumericId_DoesNotMatchRouteAndReturns404()
    {
        var response = await _client.GetAsync("/api/courses/abc", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- GET /api/courses/search ----------

    [Fact]
    public async Task Search_ByNameIsDefault_IgnoresCaseAndMatchesPartOfName()
    {
        await CreateAsync("Programsko inženjerstvo", "PI");
        await CreateAsync("Programiranje 1", "P1");
        await CreateAsync("Baze podataka", "BP");

        var courses = await GetListAsync("/api/courses/search?query=PROGRAM");

        Assert.Equal(new[] { "Programiranje 1", "Programsko inženjerstvo" }, courses!.Select(course => course.Name));
    }

    [Fact]
    public async Task Search_ByName_MatchesCroatianLettersIgnoringCase()
    {
        await CreateAsync("Programsko inženjerstvo", "PI");

        var courses = await GetListAsync($"/api/courses/search?query={Uri.EscapeDataString("INŽENJ")}&by=name");

        Assert.Equal("Programsko inženjerstvo", Assert.Single(courses!).Name);
    }

    [Theory]
    [InlineData("pi", "code")]
    [InlineData("%20pi%20", "CODE")]
    public async Task Search_ByCode_MatchesBeginningOfCode(string query, string by)
    {
        await CreateAsync("Programsko inženjerstvo", "PI-101");
        await CreateAsync("Baze podataka", "BP-201");

        var courses = await GetListAsync($"/api/courses/search?query={query}&by={by}");

        Assert.Equal(new[] { "PI-101" }, courses!.Select(course => course.Code));
    }

    [Fact]
    public async Task Search_NoMatches_ReturnsEmptyList()
    {
        await CreateAsync("Baze podataka", "BP");

        Assert.Empty((await GetListAsync("/api/courses/search?query=fizika"))!);
    }

    [Theory]
    [InlineData("/api/courses/search")]
    [InlineData("/api/courses/search?query=%20%20")]
    public async Task Search_WithoutQuery_Returns400(string url)
    {
        var response = await _client.GetAsync(url, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unesi pojam za pretraživanje.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task Search_TooLongQuery_Returns400()
    {
        var response = await _client.GetAsync(
            $"/api/courses/search?query={new string('a', CourseInputValidator.MaxNameLength + 1)}",
            Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Pojam za pretraživanje može imati najviše 120 znakova.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task Search_UnknownCriterion_Returns400ListingSupportedOnes()
    {
        var response = await _client.GetAsync("/api/courses/search?query=pi&by=professor", Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Nepoznat način pretraživanja. Podržano: name, code.", await ReadMessageAsync(response));
    }

    // ---------- Registracija modula u aplikaciji ----------

    [Fact]
    public void Application_ResolvesFacadeWithBothSearchStrategies()
    {
        using var scope = _factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CourseFacade>());
        Assert.Equal(new[] { "name", "code" },
            scope.ServiceProvider.GetServices<ICourseSearchStrategy>().Select(strategy => strategy.Criterion));
    }
}
