using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/users"), Authorize(Policy = "ManageUsers")]
public sealed class UsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    public Task<UserPage> List([FromQuery] UserQuery query, CancellationToken ct) => users.ListAsync(query, ct);

    [HttpGet("{id:long}")]
    public Task<UserDto> Get(long id, CancellationToken ct) => users.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:long}")]
    public Task<UserDto> Update(long id, ProfileRequest request, CancellationToken ct) =>
        users.UpdateAsync(id, request, ct);

    [HttpPatch("{id:long}/status")]
    public Task<UserDto> Status(long id, StatusRequest request, CancellationToken ct) =>
        users.SetStatusAsync(id, request.IsActive, ct);
}
