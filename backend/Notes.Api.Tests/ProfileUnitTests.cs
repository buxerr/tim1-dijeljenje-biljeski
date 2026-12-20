using Moq;
using Notes.Api.Profiles;

namespace Notes.Api.Tests;

public sealed class ProfileUnitTests
{
    private static SaveProfileRequest ValidRequest(
        string fullName = "Ana Horvat",
        string email = "ana.horvat@student.hr",
        string studyProgram = "Programsko inženjerstvo") =>
        new(fullName, email, studyProgram);

    [Theory]
    [InlineData(null, "ana@student.hr", "PI")]
    [InlineData("Ana", "", "PI")]
    [InlineData("Ana", "ana@student.hr", "   ")]
    public void InputValidator_RejectsMissingFields(string? fullName, string? email, string? studyProgram)
    {
        var exception = Assert.Throws<ProfileValidationException>(() =>
            new ProfileInputValidator().Validate(new SaveProfileRequest(fullName, email, studyProgram)));

        Assert.Equal("Ispuni sva polja profila.", exception.Message);
    }

    [Theory]
    [InlineData("ana.example.com")]
    [InlineData("ana@")]
    [InlineData("@student.hr")]
    public void InputValidator_RejectsInvalidEmail(string email)
    {
        var exception = Assert.Throws<ProfileValidationException>(() =>
            new ProfileInputValidator().Validate(ValidRequest(email: email)));

        Assert.Equal("Unesi ispravnu e-mail adresu.", exception.Message);
    }

    [Fact]
    public void InputValidator_RejectsNameLongerThanMaximum()
    {
        var exception = Assert.Throws<ProfileValidationException>(() =>
            new ProfileInputValidator().Validate(ValidRequest(fullName: new string('a', 121))));

        Assert.Equal("Jedno od polja je predugo.", exception.Message);
    }

    [Fact]
    public void InputValidator_RejectsStudyProgramLongerThanMaximum()
    {
        var exception = Assert.Throws<ProfileValidationException>(() =>
            new ProfileInputValidator().Validate(ValidRequest(studyProgram: new string('a', 121))));

        Assert.Equal("Jedno od polja je predugo.", exception.Message);
    }

    [Fact]
    public void InputValidator_RejectsEmailLongerThanMaximum()
    {
        var exception = Assert.Throws<ProfileValidationException>(() =>
            new ProfileInputValidator().Validate(ValidRequest(email: $"{new string('a', 250)}@x.hr")));

        Assert.Equal("Jedno od polja je predugo.", exception.Message);
    }

    [Fact]
    public void InputValidator_AcceptsWhitespaceAroundOtherwiseValidValues()
    {
        var request = new SaveProfileRequest(" Ana Horvat ", " ana@student.hr ", " Programsko inženjerstvo ");

        new ProfileInputValidator().Validate(request);
    }

    [Fact]
    public void StudentProfileFactory_TrimsValuesAndUsesSingleProfileId()
    {
        var profile = new StudentProfileFactory().Create(
            new SaveProfileRequest(" Ana Horvat ", " ana@student.hr ", " Programsko inženjerstvo "));

        Assert.Equal(1, profile.Id);
        Assert.Equal("Ana Horvat", profile.FullName);
        Assert.Equal("ana@student.hr", profile.Email);
        Assert.Equal("Programsko inženjerstvo", profile.StudyProgram);
    }

    [Fact]
    public async Task CreateStrategy_HandlesMissingProfileAndSavesFactoryResult()
    {
        var request = ValidRequest();
        var profile = new StudentProfile { FullName = "Ana Horvat", Email = "ana@student.hr", StudyProgram = "PI" };
        var repository = new Mock<IProfileRepository>();
        var factory = new Mock<ProfileFactory>();
        repository.Setup(item => item.SaveAsync(profile, CancellationToken.None)).ReturnsAsync(profile);
        factory.Setup(item => item.Create(request)).Returns(profile);
        var strategy = new CreateProfileSaveStrategy(repository.Object, factory.Object);

        Assert.True(strategy.CanHandle(null));
        Assert.False(strategy.CanHandle(profile));
        Assert.Same(profile, await strategy.SaveAsync(request, null, CancellationToken.None));
        factory.Verify(item => item.Create(request), Times.Once);
        repository.Verify(item => item.SaveAsync(profile, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateStrategy_UpdatesExistingProfileAndSavesIt()
    {
        var existing = new StudentProfile { FullName = "Old", Email = "old@student.hr", StudyProgram = "Old" };
        var request = new SaveProfileRequest(" Ana Horvat ", " ana@student.hr ", " PI ");
        var repository = new Mock<IProfileRepository>();
        repository.Setup(item => item.SaveAsync(existing, CancellationToken.None)).ReturnsAsync(existing);
        var strategy = new UpdateProfileSaveStrategy(repository.Object);

        Assert.True(strategy.CanHandle(existing));
        Assert.False(strategy.CanHandle(null));
        Assert.Same(existing, await strategy.SaveAsync(request, existing, CancellationToken.None));
        Assert.Equal("Ana Horvat", existing.FullName);
        Assert.Equal("ana@student.hr", existing.Email);
        Assert.Equal("PI", existing.StudyProgram);
        repository.Verify(item => item.SaveAsync(existing, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateStrategy_RejectsMissingExistingProfile()
    {
        var strategy = new UpdateProfileSaveStrategy(Mock.Of<IProfileRepository>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            strategy.SaveAsync(ValidRequest(), null, CancellationToken.None));
    }

    [Fact]
    public async Task Facade_GetDelegatesToRepository()
    {
        var expected = new StudentProfile { FullName = "Ana" };
        var repository = new Mock<IProfileRepository>();
        repository.Setup(item => item.GetAsync(CancellationToken.None)).ReturnsAsync(expected);
        var facade = new ProfileFacade(repository.Object, new ProfileInputValidator(), []);

        Assert.Same(expected, await facade.GetAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Facade_SaveUsesTheStrategyForANewProfile()
    {
        var request = ValidRequest();
        var expected = new StudentProfile { FullName = "Ana" };
        var repository = new Mock<IProfileRepository>();
        repository.Setup(item => item.GetAsync(CancellationToken.None)).ReturnsAsync((StudentProfile?)null);
        var strategy = new Mock<IProfileSaveStrategy>();
        strategy.Setup(item => item.CanHandle(null)).Returns(true);
        strategy.Setup(item => item.SaveAsync(request, null, CancellationToken.None)).ReturnsAsync(expected);
        var facade = new ProfileFacade(repository.Object, new ProfileInputValidator(), [strategy.Object]);

        Assert.Same(expected, await facade.SaveAsync(request, CancellationToken.None));
        strategy.Verify(item => item.SaveAsync(request, null, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Facade_SaveUsesTheStrategyForAnExistingProfile()
    {
        var request = ValidRequest();
        var existing = new StudentProfile { FullName = "Old" };
        var repository = new Mock<IProfileRepository>();
        repository.Setup(item => item.GetAsync(CancellationToken.None)).ReturnsAsync(existing);
        var strategy = new Mock<IProfileSaveStrategy>();
        strategy.Setup(item => item.CanHandle(existing)).Returns(true);
        strategy.Setup(item => item.SaveAsync(request, existing, CancellationToken.None)).ReturnsAsync(existing);
        var facade = new ProfileFacade(repository.Object, new ProfileInputValidator(), [strategy.Object]);

        Assert.Same(existing, await facade.SaveAsync(request, CancellationToken.None));
        strategy.Verify(item => item.SaveAsync(request, existing, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Facade_SaveRejectsInvalidInputBeforeReadingRepository()
    {
        var repository = new Mock<IProfileRepository>();
        var facade = new ProfileFacade(repository.Object, new ProfileInputValidator(), []);

        await Assert.ThrowsAsync<ProfileValidationException>(() =>
            facade.SaveAsync(ValidRequest(email: "bad"), CancellationToken.None));
        repository.Verify(item => item.GetAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Facade_SaveThrowsWhenNoStrategyCanHandleTheCurrentState()
    {
        var repository = new Mock<IProfileRepository>();
        repository.Setup(item => item.GetAsync(CancellationToken.None)).ReturnsAsync((StudentProfile?)null);
        var strategy = new Mock<IProfileSaveStrategy>();
        strategy.Setup(item => item.CanHandle(null)).Returns(false);
        var facade = new ProfileFacade(repository.Object, new ProfileInputValidator(), [strategy.Object]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            facade.SaveAsync(ValidRequest(), CancellationToken.None));
    }

    [Fact]
    public void ProfileResponse_MapsAllProfileProperties()
    {
        var profile = new StudentProfile
        {
            Id = 1,
            FullName = "Ana Horvat",
            Email = "ana@student.hr",
            StudyProgram = "PI",
        };

        Assert.Equal(new ProfileResponse(1, "Ana Horvat", "ana@student.hr", "PI"), ProfileResponse.From(profile));
    }
}
