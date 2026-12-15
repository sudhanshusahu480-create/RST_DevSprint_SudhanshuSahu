using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/dashboard")]
public sealed class DashboardController(DashboardService dashboards) : ControllerBase
{
    [HttpGet("administrator")]
    [Authorize(Roles = "Administrator")]
    public Task<RoleDashboard> Administrator(CancellationToken ct) => dashboards.Get(ct);

    [HttpGet("examiner")]
    [Authorize(Roles = "Examiner")]
    public Task<RoleDashboard> Examiner(CancellationToken ct) => dashboards.Get(ct);
}
