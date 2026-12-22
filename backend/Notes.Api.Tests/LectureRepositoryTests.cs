using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Notes.Api.Courses;
using Notes.Api.Data;
using Notes.Api.Lectures;

namespace Notes.Api.Tests;

// EF repozitoriji predavanja i bilješki te konfiguracije entiteta provjeravaju se
// na stvarnoj SQLite bazi u memoriji, zasebnoj za svaki test, bez mockova.
public sealed class LectureRepositoryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<NotesDbContext> _options;

    public LectureRepositoryTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<NotesDbContext>().UseSqlite(_connection).Options;
        using var database = new NotesDbContext(_options);
        database.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private NotesDbContext NewContext() => new(_options);

    private async Task<int> AddCourseAsync(string code = "PI")
    {
        await using var database = NewContext();
        var course = new Course { Name = "Predmet " + code, Code = code };
        database.Add(course);
        await database.SaveChangesAsync(Token);
        return course.Id;
    }

    private async Task<Lecture> AddLectureAsync(int courseId, string name)
    {
        await using var database = NewContext();
        return await new EfLectureRepository(database).AddAsync(new Lecture { CourseId = courseId, Name = name }, Token);
    }

    private async Task<LectureNote> AddNoteAsync(int lectureId, string title)
    {
        await using var database = NewContext();
        return await new EfLectureNoteRepository(database).AddAsync(
            new LectureNote { LectureId = lectureId, Title = title, Content = "Sadržaj", UploadedAt = Now },
            Token);
    }

    // ---------- EfLectureRepository ----------

    [Fact]
    public async Task Lectures_Add_AssignsIdAndStoresLecture()
    {
        var courseId = await AddCourseAsync();

        var saved = await AddLectureAsync(courseId, "Uvod u UML");

        Assert.True(saved.Id > 0);
        await using var database = NewContext();
        var stored = await database.Set<Lecture>().SingleAsync(Token);
        Assert.Equal((saved.Id, courseId, "Uvod u UML"), (stored.Id, stored.CourseId, stored.Name));
    }

    [Fact]
    public async Task Lectures_ListByCourse_ReturnsOnlyThatCourseInCreationOrder()
    {
        var programming = await AddCourseAsync("PI");
        var databases = await AddCourseAsync("BP");
        var first = await AddLectureAsync(programming, "Zadnji po abecedi");
        await AddLectureAsync(databases, "Relacijski model");
        var second = await AddLectureAsync(programming, "A je prvi po abecedi");

        await using var database = NewContext();
        var lectures = await new EfLectureRepository(database).ListByCourseAsync(programming, Token);

        Assert.Equal([first.Id, second.Id], lectures.Select(lecture => lecture.Id));
        Assert.Empty(await new EfLectureRepository(database).ListByCourseAsync(999, Token));
    }

    [Fact]
    public async Task Lectures_GetById_ReturnsLectureOrNullWithoutTracking()
    {
        var saved = await AddLectureAsync(await AddCourseAsync(), "Uvod u UML");

        await using var database = NewContext();
        var repository = new EfLectureRepository(database);
        var found = await repository.GetByIdAsync(saved.Id, Token);

        Assert.NotNull(found);
        Assert.Equal("Uvod u UML", found.Name);
        Assert.Null(await repository.GetByIdAsync(999, Token));
        Assert.Empty(database.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Lectures_Add_ForMissingCourse_IsRejectedByForeignKey()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => AddLectureAsync(999, "Uvod u UML"));
    }

    // ---------- EfLectureNoteRepository ----------

    [Fact]
    public async Task Notes_Add_AssignsIdAndStoresAllValues()
    {
        var lecture = await AddLectureAsync(await AddCourseAsync(), "Uvod u UML");

        var saved = await AddNoteAsync(lecture.Id, "Naslov");

        Assert.True(saved.Id > 0);
        await using var database = NewContext();
        var stored = await database.Set<LectureNote>().SingleAsync(Token);
        Assert.Equal(
            (saved.Id, lecture.Id, "Naslov", "Sadržaj", Now),
            (stored.Id, stored.LectureId, stored.Title, stored.Content, stored.UploadedAt));
    }

    [Fact]
    public async Task Notes_ListByLecture_ReturnsOnlyThatLectureInUploadOrderWithoutTracking()
    {
        var courseId = await AddCourseAsync();
        var uml = await AddLectureAsync(courseId, "Uvod u UML");
        var classes = await AddLectureAsync(courseId, "Dijagram klasa");
        var first = await AddNoteAsync(uml.Id, "Z prva");
        await AddNoteAsync(classes.Id, "Druga lekcija");
        var second = await AddNoteAsync(uml.Id, "A druga");

        await using var database = NewContext();
        var notes = await new EfLectureNoteRepository(database).ListByLectureAsync(uml.Id, Token);

        Assert.Equal([first.Id, second.Id], notes.Select(note => note.Id));
        Assert.Empty(await new EfLectureNoteRepository(database).ListByLectureAsync(999, Token));
        Assert.Empty(database.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Notes_Add_ForMissingLecture_IsRejectedByForeignKey()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => AddNoteAsync(999, "Naslov"));
    }

    [Fact]
    public async Task DeletingCourse_CascadesToLecturesAndNotes()
    {
        var courseId = await AddCourseAsync();
        var lecture = await AddLectureAsync(courseId, "Uvod u UML");
        await AddNoteAsync(lecture.Id, "Naslov");

        await using (var database = NewContext())
        {
            database.Remove(await database.Set<Course>().SingleAsync(Token));
            await database.SaveChangesAsync(Token);
        }

        await using var check = NewContext();
        Assert.Empty(await check.Set<Lecture>().ToListAsync(Token));
        Assert.Empty(await check.Set<LectureNote>().ToListAsync(Token));
    }

    // ---------- LectureConfiguration i LectureNoteConfiguration ----------

    [Fact]
    public void LectureConfiguration_MapsTableKeyRequiredNameAndCourseForeignKey()
    {
        using var database = NewContext();
        var entity = database.Model.FindEntityType(typeof(Lecture))!;

        Assert.Equal("Lectures", entity.GetTableName());
        Assert.Equal(nameof(Lecture.Id), Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        var name = entity.FindProperty(nameof(Lecture.Name))!;
        Assert.False(name.IsNullable);
        Assert.Equal(LectureInputValidator.MaxLectureNameLength, name.GetMaxLength());
        var foreignKey = Assert.Single(entity.GetForeignKeys());
        Assert.Equal(typeof(Course), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(Lecture.CourseId), Assert.Single(foreignKey.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void LectureNoteConfiguration_MapsTableKeyRequiredTextAndLectureForeignKey()
    {
        using var database = NewContext();
        var entity = database.Model.FindEntityType(typeof(LectureNote))!;

        Assert.Equal("LectureNotes", entity.GetTableName());
        Assert.Equal(nameof(LectureNote.Id), Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        var title = entity.FindProperty(nameof(LectureNote.Title))!;
        var content = entity.FindProperty(nameof(LectureNote.Content))!;
        Assert.False(title.IsNullable);
        Assert.False(content.IsNullable);
        Assert.Equal(LectureInputValidator.MaxNoteTitleLength, title.GetMaxLength());
        Assert.Equal(LectureInputValidator.MaxNoteContentLength, content.GetMaxLength());
        var foreignKey = Assert.Single(entity.GetForeignKeys());
        Assert.Equal(typeof(Lecture), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(LectureNote.LectureId), Assert.Single(foreignKey.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }
}
