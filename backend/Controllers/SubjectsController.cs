using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/subjects"), Authorize(Policy = "ManageQuestionBank")]
public sealed class SubjectsController(QuestionBankService bank) : ControllerBase
{
    [HttpGet]
    public Task<CatalogPage<SubjectDto>> List([FromQuery] CatalogQuery query, CancellationToken ct) =>
        bank.ListSubjects(query, ct);

    [HttpGet("{id:long}")]
    public Task<SubjectDto> Get(long id, CancellationToken ct) => bank.GetSubject(id, ct);

    [HttpPost, Authorize(Policy = "ManageUsers")]
    public async Task<ActionResult<SubjectDto>> Create(SubjectRequest request, CancellationToken ct)
    {
        var item = await bank.SaveSubject(null, request, ct);
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:long}"), Authorize(Policy = "ManageUsers")]
    public Task<SubjectDto> Update(long id, SubjectRequest request, CancellationToken ct) =>
        bank.SaveSubject(id, request, ct);

    [HttpDelete("{id:long}"), Authorize(Policy = "ManageUsers")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await bank.DeleteSubject(id, ct);
        return NoContent();
    }
}
