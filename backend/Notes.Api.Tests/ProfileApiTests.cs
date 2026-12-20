using System.Net;
using System.Net.Http.Json;
using Notes.Api.Profiles;

namespace Notes.Api.Tests;

// Profil sadrži osobne podatke, pa nijedan odgovor profilnog API-ja ne smije ostati u
// pregledniku ili posredničkoj predmemoriji (Cache-Control: no-store).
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

    private static void AssertNotStored(HttpResponseMessage response)
    {
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl.NoStore);
    }

    [Fact]
    public async Task Get_WithoutProfile_Returns404ThatIsNotStored()
    {
        var response = await _client.GetAsync("/api/profile");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNotStored(response);
    }

    [Fact]
    public async Task SaveThenGet_ReturnsProfileThatIsNotStored()
    {
        var saved = await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName = " Ana Horvat ", email = "ana.horvat@student.hr", studyProgram = "Programsko inženjerstvo" });

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        AssertNotStored(saved);

        var loaded = await _client.GetAsync("/api/profile");

        Assert.Equal(HttpStatusCode.OK, loaded.StatusCode);
        AssertNotStored(loaded);
        var profile = await loaded.Content.ReadFromJsonAsync<ProfileResponse>();
        Assert.NotNull(profile);
        Assert.Equal("Ana Horvat", profile.FullName);
        Assert.Equal("ana.horvat@student.hr", profile.Email);
    }

    [Fact]
    public async Task Save_InvalidEmail_Returns400ThatIsNotStored()
    {
        var response = await _client.PutAsJsonAsync(
            "/api/profile",
            new { fullName = "Ana Horvat", email = "nije-email", studyProgram = "Programsko inženjerstvo" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNotStored(response);
    }
}
