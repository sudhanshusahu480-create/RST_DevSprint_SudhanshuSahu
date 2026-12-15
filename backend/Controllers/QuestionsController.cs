using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Controllers;

[ApiController, Route("api/questions"), Authorize(Policy = "ManageQuestionBank")]
public sealed class QuestionsController(QuestionBankService bank) : ControllerBase
{
    [HttpGet]
    public Task<CatalogPage<QuestionDto>> List([FromQuery] QuestionQuery query, CancellationToken ct) =>
        bank.ListQuestions(query, ct);

    [HttpGet("{id:long}")]
    public Task<QuestionDto> Get(long id, CancellationToken ct) => bank.GetQuestion(id, ct);

    [HttpPost]
    public async Task<ActionResult<QuestionDto>> Create(QuestionRequest request, CancellationToken ct)
    {
        var item = await bank.SaveQuestion(null, request, ct);
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:long}")]
    public Task<QuestionDto> Update(long id, QuestionRequest request, CancellationToken ct) =>
        bank.SaveQuestion(id, request, ct);

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await bank.DeleteQuestion(id, ct);
        return NoContent();
    }
}
