using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Notes.Api.Courses;
using Notes.Api.Data;

namespace Notes.Api.Tests;

// EF repozitorij i konfiguracija entiteta provjeravaju se na stvarnoj SQLite bazi
// (u memoriji, zasebnoj za svaki test), bez mockova.
public sealed class CourseRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<NotesDbContext> _options;

    public CourseRepositoryTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<NotesDbContext>().UseSqlite(_connection).Options;
        using var database = new NotesDbContext(_options);
        database.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private NotesDbContext NewContext() => new(_options);

    private async Task<Course> AddAsync(string name, string code)
    {
        await using var database = NewContext();
        return await new EfCourseRepository(database).AddAsync(new Course { Name = name, Code = code }, Token);
    }

    [Fact]
    public async Task Add_AssignsIdAndStoresCourse()
    {
        var saved = await AddAsync("Baze podataka", "BP");

        Assert.True(saved.Id > 0);
        await using var database = NewContext();
        var stored = await database.Set<Course>().SingleAsync(Token);
        Assert.Equal((saved.Id, "Baze podataka", "BP"), (stored.Id, stored.Name, stored.Code));
    }

    [Fact]
    public async Task List_ReturnsEmptyListWithoutCourses()
    {
        await using var database = NewContext();

        Assert.Empty(await new EfCourseRepository(database).ListAsync(Token));
    }

    [Fact]
    public async Task List_OrdersByNameThenById()
    {
        var second = await AddAsync("Programsko inženjerstvo", "PI-2");
        var first = await AddAsync("Baze podataka", "BP");
        var third = await AddAsync("Programsko inženjerstvo", "PI-3");

        await using var database = NewContext();
        var courses = await new EfCourseRepository(database).ListAsync(Token);

        Assert.Equal(new[] { first.Id, second.Id, third.Id }, courses.Select(course => course.Id));
    }

    [Fact]
    public async Task GetById_ReturnsCourseOrNull()
    {
        var saved = await AddAsync("Baze podataka", "BP");
        await using var database = NewContext();
        var repository = new EfCourseRepository(database);

        Assert.Equal("Baze podataka", (await repository.GetByIdAsync(saved.Id, Token))?.Name);
        Assert.Null(await repository.GetByIdAsync(saved.Id + 100, Token));
    }

    [Fact]
    public async Task ReadMethods_DoNotTrackReturnedCourses()
    {
        var saved = await AddAsync("Baze podataka", "BP");
        await using var database = NewContext();
        var repository = new EfCourseRepository(database);

        await repository.ListAsync(Token);
        await repository.GetByIdAsync(saved.Id, Token);

        Assert.Empty(database.ChangeTracker.Entries<Course>());
    }

    [Fact]
    public void Configuration_MapsCoursesTableWithRequiredLimitedColumns()
    {
        using var database = NewContext();
        var entity = database.Model.FindEntityType(typeof(Course))!;

        Assert.Equal("Courses", entity.GetTableName());
        Assert.Equal(nameof(Course.Id), Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        var name = entity.FindProperty(nameof(Course.Name))!;
        var code = entity.FindProperty(nameof(Course.Code))!;
        Assert.Equal(CourseInputValidator.MaxNameLength, name.GetMaxLength());
        Assert.False(name.IsNullable);
        Assert.Equal(CourseInputValidator.MaxCodeLength, code.GetMaxLength());
        Assert.False(code.IsNullable);
    }
}
