using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Notes.Api.Courses;

namespace Notes.Api.Tests;

// Jedinični testovi modula Predmeti. Ovisnosti koje se testiraju odvojeno
// (repozitorij, tvornica, strategije) zamijenjene su Moq objektima.
public sealed class CourseUnitTests
{
    private static readonly Course ProgrammingCourse = new() { Id = 1, Name = "Programsko inženjerstvo", Code = "PI-101" };
    private static readonly Course DatabasesCourse = new() { Id = 2, Name = "Baze podataka", Code = "BP-201" };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Mock<ICourseRepository> RepositoryWith(params Course[] courses)
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);
        repository.Setup(item => item.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(courses);
        return repository;
    }

    private static CourseFacade CreateFacade(
        Mock<ICourseRepository> repository,
        CourseFactory? factory = null,
        params ICourseSearchStrategy[] strategies) =>
        new(
            repository.Object,
            new CourseInputValidator(),
            factory ?? new StandardCourseFactory(),
            strategies.Length > 0 ? strategies : new ICourseSearchStrategy[] { new NameCourseSearchStrategy(), new CodeCourseSearchStrategy() });

    private static string? MessageOf(object? value) =>
        value?.GetType().GetProperty("message")?.GetValue(value) as string;

    // ---------- CourseInputValidator ----------

    [Theory]
    [InlineData(null, "PI")]
    [InlineData("", "PI")]
    [InlineData("   ", "PI")]
    [InlineData("Programsko inženjerstvo", null)]
    [InlineData("Programsko inženjerstvo", "")]
    [InlineData("Programsko inženjerstvo", "  ")]
    public void Validator_RejectsMissingNameOrCode(string? name, string? code)
    {
        var exception = Assert.Throws<CourseValidationException>(() =>
            new CourseInputValidator().ValidateCreate(new CreateCourseRequest(name, code)));

        Assert.Equal("Unesi naziv i oznaku predmeta.", exception.Message);
    }

    [Fact]
    public void Validator_AcceptsNameAndCodeAtMaximumLength()
    {
        var request = new CreateCourseRequest(
            new string('a', CourseInputValidator.MaxNameLength),
            new string('B', CourseInputValidator.MaxCodeLength));

        new CourseInputValidator().ValidateCreate(request);
    }

    [Fact]
    public void Validator_MeasuresLengthAfterTrimming()
    {
        var request = new CreateCourseRequest(
            $"  {new string('a', CourseInputValidator.MaxNameLength)}  ",
            $" {new string('B', CourseInputValidator.MaxCodeLength)} ");

        new CourseInputValidator().ValidateCreate(request);
    }

    [Fact]
    public void Validator_RejectsNameLongerThanMaximum()
    {
        var exception = Assert.Throws<CourseValidationException>(() => new CourseInputValidator().ValidateCreate(
            new CreateCourseRequest(new string('a', CourseInputValidator.MaxNameLength + 1), "PI")));

        Assert.Equal("Naziv predmeta može imati najviše 120 znakova.", exception.Message);
    }

    [Fact]
    public void Validator_RejectsCodeLongerThanMaximum()
    {
        var exception = Assert.Throws<CourseValidationException>(() => new CourseInputValidator().ValidateCreate(
            new CreateCourseRequest("Programsko inženjerstvo", new string('B', CourseInputValidator.MaxCodeLength + 1))));

        Assert.Equal("Oznaka predmeta može imati najviše 20 znakova.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_RejectsMissingSearchTerm(string? query)
    {
        var exception = Assert.Throws<CourseValidationException>(() =>
            new CourseInputValidator().ValidateSearch(query));

        Assert.Equal("Unesi pojam za pretraživanje.", exception.Message);
    }

    [Fact]
    public void Validator_AcceptsSearchTermAtMaximumLengthAndRejectsLongerOne()
    {
        var validator = new CourseInputValidator();
        validator.ValidateSearch(new string('a', CourseInputValidator.MaxNameLength));

        var exception = Assert.Throws<CourseValidationException>(() =>
            validator.ValidateSearch(new string('a', CourseInputValidator.MaxNameLength + 1)));

        Assert.Equal("Pojam za pretraživanje može imati najviše 120 znakova.", exception.Message);
    }

    // ---------- StandardCourseFactory (Factory Method) ----------

    [Fact]
    public void Factory_TrimsNameUppercasesCodeAndLeavesIdToDatabase()
    {
        CourseFactory factory = new StandardCourseFactory();

        var course = factory.Create(new CreateCourseRequest("  Baze podataka ", " bp-201 "));

        Assert.Equal(0, course.Id);
        Assert.Equal("Baze podataka", course.Name);
        Assert.Equal("BP-201", course.Code);
    }

    [Fact]
    public void Factory_UppercasesCroatianLettersInCode()
    {
        var course = new StandardCourseFactory().Create(new CreateCourseRequest("Računarstvo", "rač-1"));

        Assert.Equal("RAČ-1", course.Code);
    }

    // ---------- Strategije pretraživanja (Strategy) ----------

    [Fact]
    public void Strategies_ExposeTheirCriterionNames()
    {
        Assert.Equal("name", new NameCourseSearchStrategy().Criterion);
        Assert.Equal("code", new CodeCourseSearchStrategy().Criterion);
    }

    [Theory]
    [InlineData("inženj", true)]
    [InlineData("INŽENJ", true)]
    [InlineData("Programsko inženjerstvo", true)]
    [InlineData("PI-101", false)]
    [InlineData("fizika", false)]
    public void NameStrategy_MatchesAnyPartOfNameIgnoringCase(string term, bool expected)
    {
        Assert.Equal(expected, new NameCourseSearchStrategy().Matches(ProgrammingCourse, term));
    }

    [Theory]
    [InlineData("pi", true)]
    [InlineData("PI-101", true)]
    [InlineData("101", false)]
    [InlineData("Programsko", false)]
    public void CodeStrategy_MatchesOnlyBeginningOfCodeIgnoringCase(string term, bool expected)
    {
        Assert.Equal(expected, new CodeCourseSearchStrategy().Matches(ProgrammingCourse, term));
    }

    // ---------- CourseFacade (Facade) ----------

    [Fact]
    public async Task Facade_GetAll_ReturnsCoursesFromRepository()
    {
        var repository = RepositoryWith(DatabasesCourse, ProgrammingCourse);

        var courses = await CreateFacade(repository).GetAllAsync(Token);

        Assert.Equal(new[] { DatabasesCourse, ProgrammingCourse }, courses);
        repository.Verify(item => item.ListAsync(Token), Times.Once);
    }

    [Fact]
    public async Task Facade_GetById_PassesIdToRepositoryAndReturnsCourse()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);
        repository.Setup(item => item.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ProgrammingCourse);

        var course = await CreateFacade(repository).GetByIdAsync(1, Token);

        Assert.Same(ProgrammingCourse, course);
        repository.Verify(item => item.GetByIdAsync(1, Token), Times.Once);
    }

    [Fact]
    public async Task Facade_GetById_ReturnsNullForMissingCourse()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);
        repository.Setup(item => item.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        Assert.Null(await CreateFacade(repository).GetByIdAsync(99, Token));
    }

    [Fact]
    public async Task Facade_Create_SavesTheCourseMadeByFactory()
    {
        var request = new CreateCourseRequest("Baze podataka", "bp");
        var madeByFactory = new Course { Name = "Baze podataka", Code = "BP" };
        var saved = new Course { Id = 7, Name = "Baze podataka", Code = "BP" };
        var factory = new Mock<CourseFactory>(MockBehavior.Strict);
        factory.Setup(item => item.Create(request)).Returns(madeByFactory);
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);
        repository.Setup(item => item.AddAsync(madeByFactory, It.IsAny<CancellationToken>())).ReturnsAsync(saved);

        var result = await CreateFacade(repository, factory.Object).CreateAsync(request, Token);

        Assert.Same(saved, result);
        factory.Verify(item => item.Create(request), Times.Once);
        repository.Verify(item => item.AddAsync(madeByFactory, Token), Times.Once);
    }

    [Fact]
    public async Task Facade_Create_NormalizesValuesBeforeSaving()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);
        repository.Setup(item => item.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course course, CancellationToken _) => course);

        await CreateFacade(repository).CreateAsync(new CreateCourseRequest(" Baze podataka ", " bp-201 "), Token);

        repository.Verify(item => item.AddAsync(
            It.Is<Course>(course => course.Name == "Baze podataka" && course.Code == "BP-201"),
            Token), Times.Once);
    }

    [Fact]
    public async Task Facade_Create_InvalidRequestDoesNotReachFactoryOrRepository()
    {
        var factory = new Mock<CourseFactory>(MockBehavior.Strict);
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);

        await Assert.ThrowsAsync<CourseValidationException>(() =>
            CreateFacade(repository, factory.Object).CreateAsync(new CreateCourseRequest("", "PI"), Token));

        factory.VerifyNoOtherCalls();
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_Search_UsesNameStrategyByDefaultWithTrimmedTerm()
    {
        var nameStrategy = new Mock<ICourseSearchStrategy>();
        nameStrategy.SetupGet(item => item.Criterion).Returns("name");
        nameStrategy.Setup(item => item.Matches(ProgrammingCourse, "prog")).Returns(true);
        var codeStrategy = new Mock<ICourseSearchStrategy>();
        codeStrategy.SetupGet(item => item.Criterion).Returns("code");
        var repository = RepositoryWith(DatabasesCourse, ProgrammingCourse);

        var courses = await CreateFacade(repository, null, nameStrategy.Object, codeStrategy.Object)
            .SearchAsync("  prog ", null, Token);

        Assert.Equal(new[] { ProgrammingCourse }, courses);
        nameStrategy.Verify(item => item.Matches(It.IsAny<Course>(), "prog"), Times.Exactly(2));
        codeStrategy.Verify(item => item.Matches(It.IsAny<Course>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("code")]
    [InlineData("CODE")]
    [InlineData("  Code ")]
    public async Task Facade_Search_SelectsStrategyByCriterionIgnoringCaseAndSpaces(string criterion)
    {
        var courses = await CreateFacade(RepositoryWith(DatabasesCourse, ProgrammingCourse))
            .SearchAsync("bp", criterion, Token);

        Assert.Equal(new[] { DatabasesCourse }, courses);
    }

    [Fact]
    public async Task Facade_Search_ReturnsEmptyListWhenNothingMatches()
    {
        var courses = await CreateFacade(RepositoryWith(DatabasesCourse, ProgrammingCourse))
            .SearchAsync("fizika", "name", Token);

        Assert.Empty(courses);
    }

    [Fact]
    public async Task Facade_Search_ReturnsEmptyListWhenThereAreNoCourses()
    {
        Assert.Empty(await CreateFacade(RepositoryWith()).SearchAsync("pi", "code", Token));
    }

    [Fact]
    public async Task Facade_Search_UnknownCriterionListsSupportedOnesWithoutLoadingCourses()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);

        var exception = await Assert.ThrowsAsync<CourseValidationException>(() =>
            CreateFacade(repository).SearchAsync("pi", "professor", Token));

        Assert.Equal("Nepoznat način pretraživanja. Podržano: name, code.", exception.Message);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_Search_MissingTermDoesNotLoadCourses()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);

        await Assert.ThrowsAsync<CourseValidationException>(() =>
            CreateFacade(repository).SearchAsync("  ", "name", Token));

        repository.VerifyNoOtherCalls();
    }

    // ---------- CourseController (stvarni Facade, mockirani repozitorij) ----------

    [Fact]
    public async Task Controller_GetAll_ReturnsOkWithResponses()
    {
        var controller = new CourseController(CreateFacade(RepositoryWith(DatabasesCourse, ProgrammingCourse)));

        var result = await controller.GetAll(Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(new[] { new CourseResponse(2, "Baze podataka", "BP-201"), new CourseResponse(1, "Programsko inženjerstvo", "PI-101") },
            Assert.IsAssignableFrom<IEnumerable<CourseResponse>>(ok.Value));
    }

    [Fact]
    public async Task Controller_GetById_ReturnsOkForExistingCourse()
    {
        var repository = new Mock<ICourseRepository>();
        repository.Setup(item => item.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ProgrammingCourse);

        var result = await new CourseController(CreateFacade(repository)).GetById(1, Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(new CourseResponse(1, "Programsko inženjerstvo", "PI-101"), ok.Value);
    }

    [Fact]
    public async Task Controller_GetById_ReturnsNotFoundWithMessage()
    {
        var repository = new Mock<ICourseRepository>();
        repository.Setup(item => item.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        var result = await new CourseController(CreateFacade(repository)).GetById(99, Token);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("Predmet nije pronađen.", MessageOf(notFound.Value));
    }

    [Fact]
    public async Task Controller_Create_ReturnsCreatedAtGetById()
    {
        var repository = new Mock<ICourseRepository>();
        repository.Setup(item => item.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course course, CancellationToken _) =>
            {
                course.Id = 5;
                return course;
            });

        var result = await new CourseController(CreateFacade(repository))
            .Create(new CreateCourseRequest("Baze podataka", "bp"), Token);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CourseController.GetById), created.ActionName);
        Assert.Equal(5, created.RouteValues!["id"]);
        Assert.Equal(new CourseResponse(5, "Baze podataka", "BP"), created.Value);
    }

    [Fact]
    public async Task Controller_Create_ReturnsBadRequestForInvalidInput()
    {
        var repository = new Mock<ICourseRepository>(MockBehavior.Strict);

        var result = await new CourseController(CreateFacade(repository))
            .Create(new CreateCourseRequest("Baze podataka", null), Token);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Unesi naziv i oznaku predmeta.", MessageOf(badRequest.Value));
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Controller_Search_ReturnsOkWithMatchingCourses()
    {
        var controller = new CourseController(CreateFacade(RepositoryWith(DatabasesCourse, ProgrammingCourse)));

        var result = await controller.Search("pi", "code", Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(new[] { new CourseResponse(1, "Programsko inženjerstvo", "PI-101") },
            Assert.IsAssignableFrom<IEnumerable<CourseResponse>>(ok.Value));
    }

    [Fact]
    public async Task Controller_Search_ReturnsBadRequestForInvalidSearch()
    {
        var controller = new CourseController(CreateFacade(new Mock<ICourseRepository>(MockBehavior.Strict)));

        var result = await controller.Search(null, null, Token);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Unesi pojam za pretraživanje.", MessageOf(badRequest.Value));
    }

    // ---------- Ugovori i registracija modula ----------

    [Fact]
    public void CourseResponse_CopiesAllCourseValues()
    {
        Assert.Equal(new CourseResponse(1, "Programsko inženjerstvo", "PI-101"), CourseResponse.From(ProgrammingCourse));
    }

    [Fact]
    public void AddCourses_RegistersModuleServicesWithExpectedLifetimes()
    {
        var services = new ServiceCollection().AddCourses();

        void AssertRegistered(Type service, Type implementation, ServiceLifetime lifetime) =>
            Assert.Contains(services, descriptor =>
                descriptor.ServiceType == service
                && descriptor.ImplementationType == implementation
                && descriptor.Lifetime == lifetime);

        AssertRegistered(typeof(ICourseRepository), typeof(EfCourseRepository), ServiceLifetime.Scoped);
        AssertRegistered(typeof(CourseInputValidator), typeof(CourseInputValidator), ServiceLifetime.Singleton);
        AssertRegistered(typeof(CourseFactory), typeof(StandardCourseFactory), ServiceLifetime.Singleton);
        AssertRegistered(typeof(ICourseSearchStrategy), typeof(NameCourseSearchStrategy), ServiceLifetime.Singleton);
        AssertRegistered(typeof(ICourseSearchStrategy), typeof(CodeCourseSearchStrategy), ServiceLifetime.Singleton);
        AssertRegistered(typeof(CourseFacade), typeof(CourseFacade), ServiceLifetime.Scoped);
    }
}
