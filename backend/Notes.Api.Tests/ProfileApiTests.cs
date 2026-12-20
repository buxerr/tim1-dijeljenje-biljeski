using System.Net;
using System.Net.Http.Json;
using Notes.Api.Profiles;

namespace Notes.Api.Tests;

public sealed class ProfileApiTests : IDisposable
{
    private readonly CoursesApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProfileApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Get_WithoutProfile_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/profile", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_ValidProfile_CreatesProfileAndGetReturnsIt()
    {
        var saved = await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName = " Ana Horvat ", email = "ana.horvat@student.hr", studyProgram = " Programsko inženjerstvo " },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var savedProfile = await saved.Content.ReadFromJsonAsync<ProfileResponse>(
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(savedProfile);
        Assert.Equal(1, savedProfile.Id);
        Assert.Equal("Ana Horvat", savedProfile.FullName);
        Assert.Equal("ana.horvat@student.hr", savedProfile.Email);
        Assert.Equal("Programsko inženjerstvo", savedProfile.StudyProgram);

        var loaded = await _client.GetFromJsonAsync<ProfileResponse>(
            "/api/profile",
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(savedProfile, loaded);
    }

    [Fact]
    public async Task Put_ExistingProfile_UpdatesTheStoredProfile()
    {
        await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName = "Ana Horvat", email = "ana@student.hr", studyProgram = "PI" },
            cancellationToken: TestContext.Current.CancellationToken);

        var update = await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName = "Niko Filipić", email = "niko@student.hr", studyProgram = "Programsko inženjerstvo" },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var loaded = await _client.GetFromJsonAsync<ProfileResponse>(
            "/api/profile",
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(loaded);
        Assert.Equal("Niko Filipić", loaded.FullName);
        Assert.Equal("niko@student.hr", loaded.Email);
        Assert.Equal("Programsko inženjerstvo", loaded.StudyProgram);
    }

    [Theory]
    [InlineData("Ana", "not-an-email", "PI")]
    [InlineData("", "ana@student.hr", "PI")]
    [InlineData("Ana", "ana@student.hr", "")]
    public async Task Put_InvalidProfile_ReturnsBadRequestAndDoesNotSave(
        string fullName,
        string email,
        string studyProgram)
    {
        var response = await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName, email, studyProgram },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(
            "/api/profile",
            TestContext.Current.CancellationToken)).StatusCode);
    }
}
