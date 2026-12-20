using Microsoft.AspNetCore.Mvc;

namespace Notes.Api.Profiles;

[ApiController]
[Route("api/profile")]
// Profile responses carry personal data (name, e-mail), so browsers and proxies must not store them.
[ResponseCache(NoStore = true)]
public sealed class ProfileController(ProfileFacade profileFacade) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken cancellationToken)
    {
        var profile = await profileFacade.GetAsync(cancellationToken);
        return profile is null ? NotFound() : Ok(ProfileResponse.From(profile));
    }

    [HttpPut]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProfileResponse>> Save(
        SaveProfileRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var profile = await profileFacade.SaveAsync(request, cancellationToken);
            return Ok(ProfileResponse.From(profile));
        }
        catch (ProfileValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
