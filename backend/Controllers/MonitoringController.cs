using ExamSphere.DTOs;
using ExamSphere.Models;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController]
public sealed class MonitoringController(MonitoringService monitoring) : ControllerBase
{
    [HttpPost("api/attempts/{attemptId:long}/activity")]
    [Authorize(Roles = "Student")]
    public Task<ActivityView> Record(long attemptId, [FromBody] ActivityRequest input, CancellationToken ct) =>
        monitoring.Record(attemptId, input, ct);

    [HttpGet("api/exams/{examId:long}/activity")]
    [Authorize(Policy = "ManageExams")]
    public Task<ActivityPage> Exam(long examId, [FromQuery] ActivityQuery query, CancellationToken ct) =>
        monitoring.ListExam(examId, query, ct);

    [HttpGet("api/attempts/{attemptId:long}/activity")]
    [Authorize(Policy = "ManageExams")]
    public Task<ActivityPage> Attempt(long attemptId, [FromQuery] ActivityQuery query, CancellationToken ct) =>
        monitoring.ListAttempt(attemptId, query, ct);
}
