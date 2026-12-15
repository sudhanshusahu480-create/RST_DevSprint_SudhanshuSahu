using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Authorize(Policy = "ManageExams")]
public sealed class ResultsController(ResultService results) : ControllerBase
{
    [HttpGet("api/results")]
    public Task<CatalogPage<ResultView>> List([FromQuery] ResultQuery query, CancellationToken ct) => results.List(query, false, null, ct);

    [HttpGet("api/exams/{examId:long}/results")]
    public Task<CatalogPage<ResultView>> Exam(long examId, [FromQuery] ResultQuery query, CancellationToken ct) =>
        results.List(query, false, examId, ct);

    [HttpGet("api/results/{id:long}")]
    public Task<ResultView> Get(long id, CancellationToken ct) => results.Detail(id, false, ct);

    [HttpPost("api/results/{id:long}/publish")]
    public Task<ResultView> Publish(long id, CancellationToken ct) => results.Publish(id, ct);
}
