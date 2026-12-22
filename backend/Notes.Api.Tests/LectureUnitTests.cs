using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Notes.Api.Courses;
using Notes.Api.Lectures;

namespace Notes.Api.Tests;

// Jedinični testovi modula Predavanja i bilješki. Repozitoriji, tvornica bilješki
// i promatrači zamijenjeni su Moq mockovima, pa se svaka klasa provjerava izolirano.
public sealed class LectureUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
    private static readonly Course Programming = new() { Id = 1, Name = "Programsko inženjerstvo", Code = "PI" };
    private static readonly Lecture Uml = new() { Id = 3, CourseId = 1, Name = "Uvod u UML" };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string? MessageOf(object? value) =>
        value?.GetType().GetProperty("message")?.GetValue(value) as string;

    private sealed class Mocks
    {
        public Mock<ICourseRepository> Courses { get; } = new(MockBehavior.Strict);
        public Mock<ILectureRepository> Lectures { get; } = new(MockBehavior.Strict);
        public Mock<ILectureNoteRepository> Notes { get; } = new(MockBehavior.Strict);
        public Mock<LectureNoteFactory> Factory { get; } = new(MockBehavior.Strict);
        public Mock<INoteUploadedObserver> Observer { get; } = new(MockBehavior.Strict);

        public LectureFacade CreateFacade() => new(
            Courses.Object,
            Lectures.Object,
            Notes.Object,
            new LectureInputValidator(),
            Factory.Object,
            new NoteUploadedPublisher([Observer.Object], NullLogger<NoteUploadedPublisher>.Instance));

        public LectureController CreateController() => new(CreateFacade());

        public Mocks WithCourse(Course? course, int id = 1)
        {
            Courses.Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            return this;
        }

        public Mocks WithLecture(Lecture? lecture, int id = 3)
        {
            Lectures.Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(lecture);
            return this;
        }

        // Tvornica vrati bilješku bez Id-a, repozitorij joj dodijeli Id 7, a promatrač primi događaj.
        public LectureNote SetupSuccessfulUpload(UploadNoteRequest request)
        {
            var note = new LectureNote { LectureId = 3, Title = request.Title!.Trim(), Content = request.Content!, UploadedAt = Now };
            Factory.Setup(factory => factory.Create(3, request)).Returns(note);
            Notes.Setup(repository => repository.AddAsync(note, It.IsAny<CancellationToken>()))
                .ReturnsAsync((LectureNote saved, CancellationToken _) =>
                {
                    saved.Id = 7;
                    return saved;
                });
            Observer.Setup(observer => observer.OnNoteUploadedAsync(It.IsAny<NoteUploadedEvent>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            return note;
        }
    }

    // ---------- LectureInputValidator ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Lecture_MissingName_Throws(string? name)
    {
        var exception = Assert.Throws<LectureValidationException>(
            () => new LectureInputValidator().ValidateLecture(new CreateLectureRequest(name)));

        Assert.Equal("Unesi naziv predavanja.", exception.Message);
    }

    [Fact]
    public void Validator_Lecture_AcceptsMaximumLengthAfterTrimming()
    {
        var name = "  " + new string('a', LectureInputValidator.MaxLectureNameLength) + "  ";

        new LectureInputValidator().ValidateLecture(new CreateLectureRequest(name));
    }

    [Fact]
    public void Validator_Lecture_TooLongName_Throws()
    {
        var exception = Assert.Throws<LectureValidationException>(() => new LectureInputValidator()
            .ValidateLecture(new CreateLectureRequest(new string('a', LectureInputValidator.MaxLectureNameLength + 1))));

        Assert.Equal("Naziv predavanja može imati najviše 120 znakova.", exception.Message);
    }

    [Theory]
    [InlineData(null, "Sadržaj")]
    [InlineData(" ", "Sadržaj")]
    [InlineData("Naslov", null)]
    [InlineData("Naslov", "\n\t ")]
    public void Validator_Note_MissingTitleOrContent_Throws(string? title, string? content)
    {
        var exception = Assert.Throws<LectureValidationException>(
            () => new LectureInputValidator().ValidateNote(new UploadNoteRequest(title, content)));

        Assert.Equal("Unesi naslov i sadržaj bilješke.", exception.Message);
    }

    [Fact]
    public void Validator_Note_AcceptsMaximumLengths()
    {
        new LectureInputValidator().ValidateNote(new UploadNoteRequest(
            " " + new string('t', LectureInputValidator.MaxNoteTitleLength) + " ",
            new string('c', LectureInputValidator.MaxNoteContentLength)));
    }

    [Fact]
    public void Validator_Note_TooLongTitle_Throws()
    {
        var exception = Assert.Throws<LectureValidationException>(() => new LectureInputValidator()
            .ValidateNote(new UploadNoteRequest(new string('t', LectureInputValidator.MaxNoteTitleLength + 1), "Sadržaj")));

        Assert.Equal("Naslov bilješke može imati najviše 120 znakova.", exception.Message);
    }

    [Fact]
    public void Validator_Note_TooLongContent_IsMeasuredWithoutTrimming()
    {
        // Sadržaj se ne skraćuje, pa se i razmaci na rubovima broje u duljinu.
        var content = " " + new string('c', LectureInputValidator.MaxNoteContentLength);

        var exception = Assert.Throws<LectureValidationException>(
            () => new LectureInputValidator().ValidateNote(new UploadNoteRequest("Naslov", content)));

        Assert.Equal("Sadržaj bilješke može imati najviše 20000 znakova.", exception.Message);
    }

    // ---------- TextLectureNoteFactory ----------

    [Fact]
    public void Factory_UsesTimeProviderAndLeavesIdToDatabase()
    {
        var time = new Mock<TimeProvider>();
        time.Setup(provider => provider.GetUtcNow()).Returns(Now);

        var note = new TextLectureNoteFactory(time.Object).Create(9, new UploadNoteRequest(" Naslov ", " Sadržaj "));

        Assert.Equal((0, 9, "Naslov", " Sadržaj ", Now), (note.Id, note.LectureId, note.Title, note.Content, note.UploadedAt));
        time.Verify(provider => provider.GetUtcNow(), Times.Once);
    }

    // ---------- LectureFacade: predavanja ----------

    [Fact]
    public async Task Facade_GetLecturesForCourse_ReturnsLecturesOfExistingCourse()
    {
        var mocks = new Mocks().WithCourse(Programming);
        mocks.Lectures.Setup(repository => repository.ListByCourseAsync(1, Token)).ReturnsAsync([Uml]);

        var lectures = await mocks.CreateFacade().GetLecturesForCourseAsync(1, Token);

        Assert.Equal([Uml], lectures);
        mocks.Courses.Verify(repository => repository.GetByIdAsync(1, Token), Times.Once);
    }

    [Fact]
    public async Task Facade_GetLecturesForCourse_MissingCourse_ThrowsWithoutListing()
    {
        var mocks = new Mocks().WithCourse(null, id: 99);

        var exception = await Assert.ThrowsAsync<LectureResourceNotFoundException>(
            () => mocks.CreateFacade().GetLecturesForCourseAsync(99, Token));

        Assert.Equal(LectureFacade.CourseNotFoundMessage, exception.Message);
        mocks.Lectures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_CreateLecture_TrimsNameAndSavesWithCourseId()
    {
        var mocks = new Mocks().WithCourse(Programming);
        Lecture? saved = null;
        mocks.Lectures.Setup(repository => repository.AddAsync(It.IsAny<Lecture>(), Token))
            .Callback((Lecture lecture, CancellationToken _) => saved = lecture)
            .ReturnsAsync((Lecture lecture, CancellationToken _) =>
            {
                lecture.Id = 4;
                return lecture;
            });

        var created = await mocks.CreateFacade().CreateLectureAsync(1, new CreateLectureRequest("  Dijagram klasa "), Token);

        Assert.Same(saved, created);
        Assert.Equal((4, 1, "Dijagram klasa"), (created.Id, created.CourseId, created.Name));
    }

    [Fact]
    public async Task Facade_CreateLecture_MissingCourse_ThrowsBeforeValidation()
    {
        var mocks = new Mocks().WithCourse(null, id: 99);

        // I neispravan naziv vraća 404 jer se postojanje predmeta provjerava prvo.
        var exception = await Assert.ThrowsAsync<LectureResourceNotFoundException>(
            () => mocks.CreateFacade().CreateLectureAsync(99, new CreateLectureRequest(null), Token));

        Assert.Equal(LectureFacade.CourseNotFoundMessage, exception.Message);
        mocks.Lectures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_CreateLecture_InvalidName_DoesNotSave()
    {
        var mocks = new Mocks().WithCourse(Programming);

        await Assert.ThrowsAsync<LectureValidationException>(
            () => mocks.CreateFacade().CreateLectureAsync(1, new CreateLectureRequest(" "), Token));

        mocks.Lectures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_GetLecture_ReturnsRepositoryResultIncludingNull()
    {
        var mocks = new Mocks().WithLecture(Uml).WithLecture(null, id: 99);
        var facade = mocks.CreateFacade();

        Assert.Same(Uml, await facade.GetLectureAsync(3, Token));
        Assert.Null(await facade.GetLectureAsync(99, Token));
        mocks.Courses.VerifyNoOtherCalls();
    }

    // ---------- LectureFacade: bilješke i Observer ----------

    [Fact]
    public async Task Facade_GetNotes_ReturnsNotesOfExistingLecture()
    {
        var mocks = new Mocks().WithLecture(Uml);
        var note = new LectureNote { Id = 7, LectureId = 3, Title = "Naslov", Content = "Sadržaj", UploadedAt = Now };
        mocks.Notes.Setup(repository => repository.ListByLectureAsync(3, Token)).ReturnsAsync([note]);

        Assert.Equal([note], await mocks.CreateFacade().GetNotesAsync(3, Token));
    }

    [Fact]
    public async Task Facade_GetNotes_MissingLecture_ThrowsWithoutListing()
    {
        var mocks = new Mocks().WithLecture(null, id: 99);

        var exception = await Assert.ThrowsAsync<LectureResourceNotFoundException>(
            () => mocks.CreateFacade().GetNotesAsync(99, Token));

        Assert.Equal(LectureFacade.LectureNotFoundMessage, exception.Message);
        mocks.Notes.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_UploadNote_CreatesWithFactory_SavesAndThenPublishesEvent()
    {
        var mocks = new Mocks().WithLecture(Uml);
        var request = new UploadNoteRequest(" Naslov ", "Sadržaj");
        var note = new LectureNote { LectureId = 3, Title = "Naslov", Content = "Sadržaj", UploadedAt = Now };
        var sequence = new List<string>();
        mocks.Factory.Setup(factory => factory.Create(3, request)).Callback(() => sequence.Add("factory")).Returns(note);
        mocks.Notes.Setup(repository => repository.AddAsync(note, Token))
            .Callback(() => sequence.Add("save"))
            .ReturnsAsync((LectureNote saved, CancellationToken _) =>
            {
                saved.Id = 7;
                return saved;
            });
        mocks.Observer.Setup(observer => observer.OnNoteUploadedAsync(It.IsAny<NoteUploadedEvent>(), Token))
            .Callback(() => sequence.Add("publish"))
            .Returns(Task.CompletedTask);

        var uploaded = await mocks.CreateFacade().UploadNoteAsync(3, request, Token);

        Assert.Same(note, uploaded);
        Assert.Equal(7, uploaded.Id);
        Assert.Equal(["factory", "save", "publish"], sequence);
        mocks.Observer.Verify(
            observer => observer.OnNoteUploadedAsync(new NoteUploadedEvent(7, 3, Now), Token),
            Times.Once);
    }

    [Fact]
    public async Task Facade_UploadNote_MissingLecture_DoesNotCreateSaveOrPublish()
    {
        var mocks = new Mocks().WithLecture(null, id: 99);

        var exception = await Assert.ThrowsAsync<LectureResourceNotFoundException>(
            () => mocks.CreateFacade().UploadNoteAsync(99, new UploadNoteRequest("Naslov", "Sadržaj"), Token));

        Assert.Equal(LectureFacade.LectureNotFoundMessage, exception.Message);
        mocks.Factory.VerifyNoOtherCalls();
        mocks.Notes.VerifyNoOtherCalls();
        mocks.Observer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Facade_UploadNote_InvalidInput_DoesNotCreateSaveOrPublish()
    {
        var mocks = new Mocks().WithLecture(Uml);

        await Assert.ThrowsAsync<LectureValidationException>(
            () => mocks.CreateFacade().UploadNoteAsync(3, new UploadNoteRequest("Naslov", ""), Token));

        mocks.Factory.VerifyNoOtherCalls();
        mocks.Notes.VerifyNoOtherCalls();
        mocks.Observer.VerifyNoOtherCalls();
    }

    // ---------- NoteUploadedPublisher i LoggingNoteUploadedObserver ----------

    private static readonly NoteUploadedEvent Uploaded = new(7, 3, Now);

    [Fact]
    public async Task Publisher_CallsObserversInRegistrationOrderWithSameEventAndToken()
    {
        var order = new List<string>();
        var first = new Mock<INoteUploadedObserver>(MockBehavior.Strict);
        var second = new Mock<INoteUploadedObserver>(MockBehavior.Strict);
        first.Setup(observer => observer.OnNoteUploadedAsync(Uploaded, Token)).Callback(() => order.Add("first")).Returns(Task.CompletedTask);
        second.Setup(observer => observer.OnNoteUploadedAsync(Uploaded, Token)).Callback(() => order.Add("second")).Returns(Task.CompletedTask);

        await new NoteUploadedPublisher([first.Object, second.Object], NullLogger<NoteUploadedPublisher>.Instance)
            .PublishAsync(Uploaded, Token);

        Assert.Equal(["first", "second"], order);
    }

    [Fact]
    public async Task Publisher_WithoutObservers_DoesNothing()
    {
        await new NoteUploadedPublisher([], NullLogger<NoteUploadedPublisher>.Instance).PublishAsync(Uploaded, Token);
    }

    [Fact]
    public async Task Publisher_FailingObserver_IsLoggedAsWarningAndNextObserverStillRuns()
    {
        var failure = new InvalidOperationException("Promatrač nije dostupan.");
        var failing = new Mock<INoteUploadedObserver>();
        failing.Setup(observer => observer.OnNoteUploadedAsync(Uploaded, Token)).ThrowsAsync(failure);
        var next = new Mock<INoteUploadedObserver>();
        next.Setup(observer => observer.OnNoteUploadedAsync(Uploaded, Token)).Returns(Task.CompletedTask);
        var logger = new Mock<ILogger<NoteUploadedPublisher>>();

        await new NoteUploadedPublisher([failing.Object, next.Object], logger.Object).PublishAsync(Uploaded, Token);

        next.Verify(observer => observer.OnNoteUploadedAsync(Uploaded, Token), Times.Once);
        logger.Verify(
            log => log.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state!.ToString()!.Contains("bilješku 7")),
                failure,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Publisher_Cancellation_IsNotSwallowedAndStopsOtherObservers()
    {
        var cancelling = new Mock<INoteUploadedObserver>();
        cancelling.Setup(observer => observer.OnNoteUploadedAsync(Uploaded, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        var next = new Mock<INoteUploadedObserver>(MockBehavior.Strict);
        var logger = new Mock<ILogger<NoteUploadedPublisher>>(MockBehavior.Strict);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new NoteUploadedPublisher([cancelling.Object, next.Object], logger.Object).PublishAsync(Uploaded, Token));

        next.VerifyNoOtherCalls();
        logger.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LoggingObserver_LogsInformationAndCompletes()
    {
        var logger = new Mock<ILogger<LoggingNoteUploadedObserver>>();

        var task = new LoggingNoteUploadedObserver(logger.Object).OnNoteUploadedAsync(Uploaded, Token);
        await task;

        Assert.True(task.IsCompletedSuccessfully);
        logger.Verify(
            log => log.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state!.ToString() == "Učitana je bilješka 7 na predavanje 3."),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    // ---------- LectureController (stvarni Facade, mockirani repozitoriji) ----------

    [Fact]
    public async Task Controller_GetLectures_ReturnsOkWithResponses()
    {
        var mocks = new Mocks().WithCourse(Programming);
        mocks.Lectures.Setup(repository => repository.ListByCourseAsync(1, Token)).ReturnsAsync([Uml]);

        var result = await mocks.CreateController().GetLectures(1, Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal([new LectureResponse(3, 1, "Uvod u UML")], Assert.IsAssignableFrom<IEnumerable<LectureResponse>>(ok.Value));
    }

    [Fact]
    public async Task Controller_GetLectures_MissingCourse_ReturnsNotFoundWithMessage()
    {
        var result = await new Mocks().WithCourse(null, id: 99).CreateController().GetLectures(99, Token);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("Predmet nije pronađen.", MessageOf(notFound.Value));
    }

    [Fact]
    public async Task Controller_CreateLecture_ReturnsCreatedAtGetLecture()
    {
        var mocks = new Mocks().WithCourse(Programming);
        mocks.Lectures.Setup(repository => repository.AddAsync(It.IsAny<Lecture>(), Token))
            .ReturnsAsync((Lecture lecture, CancellationToken _) =>
            {
                lecture.Id = 4;
                return lecture;
            });

        var result = await mocks.CreateController().CreateLecture(1, new CreateLectureRequest(" Dijagram klasa "), Token);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(LectureController.GetLecture), created.ActionName);
        Assert.Equal(4, created.RouteValues!["id"]);
        Assert.Equal(new LectureResponse(4, 1, "Dijagram klasa"), created.Value);
    }

    [Fact]
    public async Task Controller_CreateLecture_InvalidName_ReturnsBadRequestWithMessage()
    {
        var result = await new Mocks().WithCourse(Programming).CreateController()
            .CreateLecture(1, new CreateLectureRequest(""), Token);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Unesi naziv predavanja.", MessageOf(badRequest.Value));
    }

    [Fact]
    public async Task Controller_GetLecture_ReturnsOkOrNotFound()
    {
        var controller = new Mocks().WithLecture(Uml).WithLecture(null, id: 99).CreateController();

        var ok = Assert.IsType<OkObjectResult>((await controller.GetLecture(3, Token)).Result);
        Assert.Equal(new LectureResponse(3, 1, "Uvod u UML"), ok.Value);

        var notFound = Assert.IsType<NotFoundObjectResult>((await controller.GetLecture(99, Token)).Result);
        Assert.Equal("Predavanje nije pronađeno.", MessageOf(notFound.Value));
    }

    [Fact]
    public async Task Controller_GetNotes_ReturnsOkWithResponsesOrNotFound()
    {
        var mocks = new Mocks().WithLecture(Uml).WithLecture(null, id: 99);
        var note = new LectureNote { Id = 7, LectureId = 3, Title = "Naslov", Content = "Sadržaj", UploadedAt = Now };
        mocks.Notes.Setup(repository => repository.ListByLectureAsync(3, Token)).ReturnsAsync([note]);
        var controller = mocks.CreateController();

        var ok = Assert.IsType<OkObjectResult>((await controller.GetNotes(3, Token)).Result);
        Assert.Equal([new NoteResponse(7, 3, "Naslov", "Sadržaj", Now)], Assert.IsAssignableFrom<IEnumerable<NoteResponse>>(ok.Value));

        var notFound = Assert.IsType<NotFoundObjectResult>((await controller.GetNotes(99, Token)).Result);
        Assert.Equal("Predavanje nije pronađeno.", MessageOf(notFound.Value));
    }

    [Fact]
    public async Task Controller_UploadNote_ReturnsCreatedAtGetNotes()
    {
        var mocks = new Mocks().WithLecture(Uml);
        var request = new UploadNoteRequest(" Naslov ", "Sadržaj");
        mocks.SetupSuccessfulUpload(request);

        var result = await mocks.CreateController().UploadNote(3, request, Token);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(LectureController.GetNotes), created.ActionName);
        Assert.Equal(3, created.RouteValues!["lectureId"]);
        Assert.Equal(new NoteResponse(7, 3, "Naslov", "Sadržaj", Now), created.Value);
    }

    [Fact]
    public async Task Controller_UploadNote_InvalidInput_ReturnsBadRequestWithMessage()
    {
        var result = await new Mocks().WithLecture(Uml).CreateController()
            .UploadNote(3, new UploadNoteRequest(new string('t', 121), "Sadržaj"), Token);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Naslov bilješke može imati najviše 120 znakova.", MessageOf(badRequest.Value));
    }

    // ---------- Ugovori, iznimke i registracija modula ----------

    [Fact]
    public void Responses_CopyAllEntityValues()
    {
        var note = new LectureNote { Id = 7, LectureId = 3, Title = "Naslov", Content = "Sadržaj", UploadedAt = Now };

        Assert.Equal(new LectureResponse(3, 1, "Uvod u UML"), LectureResponse.From(Uml));
        Assert.Equal(new NoteResponse(7, 3, "Naslov", "Sadržaj", Now), NoteResponse.From(note));
    }

    [Fact]
    public void Exceptions_KeepTheirMessage()
    {
        Assert.Equal("a", new LectureValidationException("a").Message);
        Assert.Equal("b", new LectureResourceNotFoundException("b").Message);
    }

    [Fact]
    public void AddLecturesAndNotes_RegistersModuleServicesWithExpectedLifetimes()
    {
        var services = new ServiceCollection().AddLecturesAndNotes();

        void AssertRegistered(Type service, Type implementation, ServiceLifetime lifetime) =>
            Assert.Contains(services, descriptor =>
                descriptor.ServiceType == service
                && descriptor.ImplementationType == implementation
                && descriptor.Lifetime == lifetime);

        AssertRegistered(typeof(ILectureRepository), typeof(EfLectureRepository), ServiceLifetime.Scoped);
        AssertRegistered(typeof(ILectureNoteRepository), typeof(EfLectureNoteRepository), ServiceLifetime.Scoped);
        AssertRegistered(typeof(LectureInputValidator), typeof(LectureInputValidator), ServiceLifetime.Singleton);
        AssertRegistered(typeof(LectureNoteFactory), typeof(TextLectureNoteFactory), ServiceLifetime.Singleton);
        AssertRegistered(typeof(INoteUploadedObserver), typeof(LoggingNoteUploadedObserver), ServiceLifetime.Singleton);
        AssertRegistered(typeof(NoteUploadedPublisher), typeof(NoteUploadedPublisher), ServiceLifetime.Scoped);
        AssertRegistered(typeof(LectureFacade), typeof(LectureFacade), ServiceLifetime.Scoped);
        var time = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TimeProvider));
        Assert.Same(TimeProvider.System, time.ImplementationInstance);
    }

    [Fact]
    public void AddLecturesAndNotes_KeepsAnAlreadyRegisteredTimeProvider()
    {
        var fixedTime = new FixedTimeProvider(Now);
        var services = new ServiceCollection().AddSingleton<TimeProvider>(fixedTime).AddLecturesAndNotes();

        var time = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TimeProvider));
        Assert.Same(fixedTime, time.ImplementationInstance);
    }
}
