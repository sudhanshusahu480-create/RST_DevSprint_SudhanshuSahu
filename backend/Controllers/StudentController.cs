using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/student"), Authorize(Roles = "Student")]
public sealed class StudentController(StudentPortal portal, AttemptFinalizer finalizer, ResultService results) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<StudentDashboard> Dashboard(CancellationToken ct) => results.Dashboard(portal, ct);

    [HttpPost("exams/{id:long}/submit")]
    public async Task<IActionResult> Submit(long id, CancellationToken ct)
    {
        var student = (UserDto)HttpContext.Items[typeof(UserDto)]!;
        await finalizer.Submit(id, student.Id, ct);
        return NoContent();
    }

    [HttpGet("results")]
    public Task<CatalogPage<ResultView>> Results([FromQuery] ResultQuery query, CancellationToken ct) =>
        results.List(query, true, null, ct);

    [HttpGet("results/{id:long}")]
    public Task<ResultView> Result(long id, CancellationToken ct) => results.Detail(id, true, ct);

    [HttpGet("exams")]
    public Task<List<StudentExam>> Exams(CancellationToken ct) => portal.Exams(ct);

    [HttpPost("exams/{id:long}/start")]
    public Task<AttemptView> Start(long id, CancellationToken ct) => portal.Open(id, true, ct);

    [HttpGet("exams/{id:long}/attempt")]
    public Task<AttemptView> Resume(long id, CancellationToken ct) => portal.Open(id, false, ct);

    [HttpPut("exams/{id:long}/answers/{questionId:long}")]
    public async Task<IActionResult> Save(long id, long questionId, AnswerRequest input, CancellationToken ct)
    {
        await portal.Save(id, questionId, input, ct);
        return NoContent();
    }
}
