using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/exams"), Authorize(Policy = "ManageExams")]
public sealed class ExamsController(ExamService service) : ControllerBase
{
    [HttpGet]
    public Task<ExamPage> List([FromQuery] ExamQuery query, CancellationToken ct) => service.List(query, ct);

    [HttpGet("{id:long}"), HttpGet("{id:long}/review")]
    public Task<ExamDetails> Get(long id, CancellationToken ct) => service.Get(id, ct);

    [HttpPost]
    public async Task<ActionResult<ExamDetails>> Create(ExamDraftRequest input, CancellationToken ct)
    {
        var result = await service.Save(null, input, ct);
        return Created($"/api/exams/{result.Exam.Id}", result);
    }

    [HttpPut("{id:long}")]
    public Task<ExamDetails> Update(long id, ExamDraftRequest input, CancellationToken ct) => service.Save(id, input, ct);

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await service.Delete(id, ct);
        return NoContent();
    }

    [HttpPut("{id:long}/questions")]
    public Task<ExamDetails> Questions(long id, ExamQuestionsRequest input, CancellationToken ct) =>
        service.ReplaceQuestions(id, input, ct);

    [HttpPut("{id:long}/students")]
    public Task<ExamDetails> Students(long id, ExamStudentsRequest input, CancellationToken ct) =>
        service.ReplaceStudents(id, input, ct);

    [HttpGet("question-choices")]
    public Task<CatalogPage<ExamQuestionChoice>> QuestionChoices([FromQuery] long subjectId, [FromQuery] ExamQuestionQuery query, CancellationToken ct) =>
        service.QuestionChoices(subjectId, query, ct);

    [HttpGet("eligible-students")]
    public Task<CatalogPage<ExamStudentChoice>> EligibleStudents([FromQuery] long subjectId, [FromQuery] CatalogQuery query, CancellationToken ct) =>
        service.EligibleStudents(subjectId, query, ct);

    [HttpPost("{id:long}/publish")]
    public Task<ExamDetails> Publish(long id, CancellationToken ct) => service.Publish(id, ct);
}
