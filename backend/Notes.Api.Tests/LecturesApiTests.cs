using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Notes.Api.Data;
using Notes.Api.Courses;
using Notes.Api.Lectures;

namespace Notes.Api.Tests;

// Integracijski testovi: stvarne HTTP rute LectureControllera kroz WebApplicationFactory,
// stvarni Facade, validator, tvornica, EF repozitoriji i zasebna privremena SQLite
// datoteka za svaki test. Ništa nije mockirano; dodaje se samo fiksno vrijeme i
// promatrač koji bilježi objavljene događaje.
public sealed class LecturesApiTests : IDisposable
{
    private static readonly DateTimeOffset UploadTime = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    private readonly CoursesApiFactory _factory = new();
    private readonly RecordingNoteObserver _observer = new();
    private readonly HttpClient _client;

    // Isti API kao u produkciji, uz fiksno vrijeme i dodatnog promatrača koji bilježi događaje.
    public LecturesApiTests()
    {
        _client = _factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(UploadTime));
                services.AddSingleton<INoteUploadedObserver>(_observer);
            }))
            .CreateClient();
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

    private async Task<int> CreateCourseAsync(string name = "Programsko inženjerstvo", string code = "PI")
    {
        var response = await _client.PostAsJsonAsync("/api/courses", new { name, code }, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CourseResponse>(Token))!.Id;
    }

    private async Task<LectureResponse> CreateLectureAsync(int courseId, string name)
    {
        var response = await _client.PostAsJsonAsync($"/api/courses/{courseId}/lectures", new { name }, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LectureResponse>(Token))!;
    }

    private async Task<NoteResponse> UploadNoteAsync(int lectureId, string title, string content = "Sadržaj")
    {
        var response = await _client.PostAsJsonAsync($"/api/lectures/{lectureId}/notes", new { title, content }, Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<NoteResponse>(Token))!;
    }

    // Predavanja

    [Fact]
    public async Task GetLectures_CourseWithoutLectures_ReturnsEmptyList()
    {
        var courseId = await CreateCourseAsync();

        var lectures = await _client.GetFromJsonAsync<List<LectureResponse>>($"/api/courses/{courseId}/lectures", Token);

        Assert.NotNull(lectures);
        Assert.Empty(lectures);
    }

    [Fact]
    public async Task GetLectures_MissingCourse_Returns404WithMessage()
    {
        var response = await _client.GetAsync("/api/courses/999/lectures", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predmet nije pronađen.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task CreateLecture_Valid_Returns201WithLocationAndTrimmedName()
    {
        var courseId = await CreateCourseAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/courses/{courseId}/lectures",
            new { name = "  Uvod u UML " }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<LectureResponse>(Token);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(courseId, created.CourseId);
        Assert.Equal("Uvod u UML", created.Name);
        Assert.Equal($"/api/lectures/{created.Id}", response.Headers.Location?.AbsolutePath);

        var fetched = await _client.GetFromJsonAsync<LectureResponse>($"/api/lectures/{created.Id}", Token);
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task GetLectures_ReturnsOnlyLecturesOfThatCourseInCreationOrder()
    {
        var programming = await CreateCourseAsync("Programsko inženjerstvo", "PI");
        var databases = await CreateCourseAsync("Baze podataka", "BP");
        await CreateLectureAsync(programming, "Uvod u UML");
        await CreateLectureAsync(databases, "Relacijski model");
        await CreateLectureAsync(programming, "Dijagram klasa");

        var lectures = await _client.GetFromJsonAsync<List<LectureResponse>>($"/api/courses/{programming}/lectures", Token);

        Assert.Equal(new[] { "Uvod u UML", "Dijagram klasa" }, lectures!.Select(lecture => lecture.Name));
        Assert.All(lectures!, lecture => Assert.Equal(programming, lecture.CourseId));
    }

    [Fact]
    public async Task CreateLecture_MissingCourse_Returns404WithMessage()
    {
        var response = await _client.PostAsJsonAsync("/api/courses/999/lectures", new { name = "Uvod u UML" }, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predmet nije pronađen.", await ReadMessageAsync(response));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData((string?)null)]
    public async Task CreateLecture_MissingName_Returns400(string? name)
    {
        var courseId = await CreateCourseAsync();

        var response = await _client.PostAsJsonAsync($"/api/courses/{courseId}/lectures", new { name }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unesi naziv predavanja.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task CreateLecture_TooLongName_Returns400AndDoesNotSave()
    {
        var courseId = await CreateCourseAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/courses/{courseId}/lectures",
            new { name = new string('a', LectureInputValidator.MaxLectureNameLength + 1) }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await _client.GetFromJsonAsync<List<LectureResponse>>($"/api/courses/{courseId}/lectures", Token))!);
    }

    [Fact]
    public async Task GetLecture_Missing_Returns404WithMessage()
    {
        var response = await _client.GetAsync("/api/lectures/999", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predavanje nije pronađeno.", await ReadMessageAsync(response));
    }

    // Bilješke

    [Fact]
    public async Task UploadNote_Valid_Returns201WithSavedNote()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var response = await _client.PostAsJsonAsync(
            $"/api/lectures/{lecture.Id}/notes",
            new { title = "  Bilješke s prvog sata ", content = "Dijagram klasa i veze." }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var note = await response.Content.ReadFromJsonAsync<NoteResponse>(Token);
        Assert.NotNull(note);
        Assert.True(note.Id > 0);
        Assert.Equal(lecture.Id, note.LectureId);
        Assert.Equal("Bilješke s prvog sata", note.Title);
        Assert.Equal("Dijagram klasa i veze.", note.Content);
        Assert.Equal(UploadTime, note.UploadedAt);
        Assert.Equal($"/api/lectures/{lecture.Id}/notes", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task GetNotes_LectureWithoutNotes_ReturnsEmptyList()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var notes = await _client.GetFromJsonAsync<List<NoteResponse>>($"/api/lectures/{lecture.Id}/notes", Token);

        Assert.NotNull(notes);
        Assert.Empty(notes);
    }

    [Fact]
    public async Task GetNotes_ReturnsOnlyNotesOfThatLectureInUploadOrder()
    {
        var courseId = await CreateCourseAsync();
        var uml = await CreateLectureAsync(courseId, "Uvod u UML");
        var classes = await CreateLectureAsync(courseId, "Dijagram klasa");
        var first = await UploadNoteAsync(uml.Id, "Prva bilješka");
        await UploadNoteAsync(classes.Id, "Bilješka drugog predavanja");
        var second = await UploadNoteAsync(uml.Id, "Druga bilješka");

        var notes = await _client.GetFromJsonAsync<List<NoteResponse>>($"/api/lectures/{uml.Id}/notes", Token);

        Assert.Equal(new[] { first, second }, notes);
    }

    [Fact]
    public async Task GetNotes_MissingLecture_Returns404WithMessage()
    {
        var response = await _client.GetAsync("/api/lectures/999/notes", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predavanje nije pronađeno.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task UploadNote_MissingLecture_Returns404AndNotifiesNoObserver()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/lectures/999/notes",
            new { title = "Bilješka", content = "Sadržaj" }, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predavanje nije pronađeno.", await ReadMessageAsync(response));
        Assert.Empty(_observer.Events);
    }

    [Theory]
    [InlineData("", "Sadržaj")]
    [InlineData("   ", "Sadržaj")]
    [InlineData(null, "Sadržaj")]
    [InlineData("Bilješka", "")]
    [InlineData("Bilješka", "  \n ")]
    [InlineData("Bilješka", null)]
    public async Task UploadNote_MissingTitleOrContent_Returns400AndNotifiesNoObserver(string? title, string? content)
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var response = await _client.PostAsJsonAsync($"/api/lectures/{lecture.Id}/notes", new { title, content }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unesi naslov i sadržaj bilješke.", await ReadMessageAsync(response));
        Assert.Empty(_observer.Events);
    }

    [Fact]
    public async Task UploadNote_TooLongContent_Returns400AndDoesNotSave()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var response = await _client.PostAsJsonAsync(
            $"/api/lectures/{lecture.Id}/notes",
            new { title = "Bilješka", content = new string('a', LectureInputValidator.MaxNoteContentLength + 1) }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await _client.GetFromJsonAsync<List<NoteResponse>>($"/api/lectures/{lecture.Id}/notes", Token))!);
    }

    // Observer kroz cijeli API

    [Fact]
    public async Task UploadNote_PublishesEventForSavedNote()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var note = await UploadNoteAsync(lecture.Id, "Bilješke s prvog sata");

        var uploaded = Assert.Single(_observer.Events);
        Assert.Equal(new NoteUploadedEvent(note.Id, lecture.Id, UploadTime), uploaded);
    }

    // Baza, rubni slučajevi i registracija modula

    private async Task<(List<Lecture> Lectures, List<LectureNote> Notes)> ReadDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<NotesDbContext>();
        return (
            await database.Set<Lecture>().AsNoTracking().OrderBy(lecture => lecture.Id).ToListAsync(Token),
            await database.Set<LectureNote>().AsNoTracking().OrderBy(note => note.Id).ToListAsync(Token));
    }

    [Fact]
    public async Task CreateLectureAndUploadNote_SaveLinkedRowsInDatabase()
    {
        var courseId = await CreateCourseAsync();
        var lecture = await CreateLectureAsync(courseId, "  Uvod u UML ");
        var note = await UploadNoteAsync(lecture.Id, "  Naslov ", "  sadržaj s razmacima \n");

        var (lectures, notes) = await ReadDatabaseAsync();

        var storedLecture = Assert.Single(lectures);
        Assert.Equal((lecture.Id, courseId, "Uvod u UML"), (storedLecture.Id, storedLecture.CourseId, storedLecture.Name));
        var storedNote = Assert.Single(notes);
        Assert.Equal(
            (note.Id, lecture.Id, "Naslov", "  sadržaj s razmacima \n", UploadTime),
            (storedNote.Id, storedNote.LectureId, storedNote.Title, storedNote.Content, storedNote.UploadedAt));
    }

    [Fact]
    public async Task InvalidRequests_SaveNothingInDatabase()
    {
        var courseId = await CreateCourseAsync();
        var lecture = await CreateLectureAsync(courseId, "Uvod u UML");

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(
            $"/api/courses/{courseId}/lectures", new { name = " " }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync(
            "/api/courses/999/lectures", new { name = "Uvod" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(
            $"/api/lectures/{lecture.Id}/notes", new { title = "", content = "Sadržaj" }, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync(
            "/api/lectures/999/notes", new { title = "Naslov", content = "Sadržaj" }, Token)).StatusCode);

        var (lectures, notes) = await ReadDatabaseAsync();
        Assert.Equal([lecture.Id], lectures.Select(item => item.Id));
        Assert.Empty(notes);
    }

    [Fact]
    public async Task CreateLecture_MaximumNameLength_Returns201()
    {
        var courseId = await CreateCourseAsync();
        var name = new string('a', LectureInputValidator.MaxLectureNameLength);

        var response = await _client.PostAsJsonAsync($"/api/courses/{courseId}/lectures", new { name }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(name, (await response.Content.ReadFromJsonAsync<LectureResponse>(Token))!.Name);
    }

    [Fact]
    public async Task CreateLecture_MissingCourseWithInvalidName_Returns404()
    {
        // Facade prvo provjerava predmet, pa nepostojeći predmet ima prednost pred greškom unosa.
        var response = await _client.PostAsJsonAsync("/api/courses/999/lectures", new { name = "" }, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Predmet nije pronađen.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task UploadNote_TooLongTitle_Returns400WithMessage()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");

        var response = await _client.PostAsJsonAsync(
            $"/api/lectures/{lecture.Id}/notes",
            new { title = new string('t', LectureInputValidator.MaxNoteTitleLength + 1), content = "Sadržaj" },
            Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Naslov bilješke može imati najviše 120 znakova.", await ReadMessageAsync(response));
        Assert.Empty(_observer.Events);
    }

    [Fact]
    public async Task UploadNote_MaximumContentLength_Returns201()
    {
        var lecture = await CreateLectureAsync(await CreateCourseAsync(), "Uvod u UML");
        var content = new string('c', LectureInputValidator.MaxNoteContentLength);

        var response = await _client.PostAsJsonAsync($"/api/lectures/{lecture.Id}/notes", new { title = "Naslov", content }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(content, (await response.Content.ReadFromJsonAsync<NoteResponse>(Token))!.Content);
    }

    [Theory]
    [InlineData("/api/courses/abc/lectures")]
    [InlineData("/api/lectures/abc")]
    [InlineData("/api/lectures/abc/notes")]
    public async Task Routes_NonNumericId_Return404(string url)
    {
        var response = await _client.GetAsync(url, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateLecture_InvalidJson_Returns400()
    {
        var courseId = await CreateCourseAsync();
        using var content = new StringContent("{ neispravno", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync($"/api/courses/{courseId}/lectures", content, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await ReadDatabaseAsync()).Lectures);
    }

    [Fact]
    public async Task UploadNote_FailingObserver_StillReturns201AndSavesNote()
    {
        using var factory = new CoursesApiFactory();
        using var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<INoteUploadedObserver, FailingNoteObserver>()))
            .CreateClient();
        var course = await client.PostAsJsonAsync("/api/courses", new { name = "Programsko inženjerstvo", code = "PI" }, Token);
        var courseId = (await course.Content.ReadFromJsonAsync<CourseResponse>(Token))!.Id;
        var lecture = await client.PostAsJsonAsync($"/api/courses/{courseId}/lectures", new { name = "Uvod u UML" }, Token);
        var lectureId = (await lecture.Content.ReadFromJsonAsync<LectureResponse>(Token))!.Id;

        var response = await client.PostAsJsonAsync($"/api/lectures/{lectureId}/notes", new { title = "Naslov", content = "Sadržaj" }, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var notes = await client.GetFromJsonAsync<List<NoteResponse>>($"/api/lectures/{lectureId}/notes", Token);
        Assert.Equal("Naslov", Assert.Single(notes!).Title);
    }

    [Fact]
    public void Application_RegistersLectureModuleWithLoggingObserver()
    {
        using var scope = _factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<LectureFacade>());
        Assert.Contains(
            scope.ServiceProvider.GetServices<INoteUploadedObserver>(),
            observer => observer is LoggingNoteUploadedObserver);
    }
}
