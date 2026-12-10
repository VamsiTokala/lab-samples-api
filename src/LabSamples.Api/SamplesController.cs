using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using LabSamples.Core;
using Microsoft.AspNetCore.Mvc;

namespace LabSamples.Api;

public sealed record RegisterSampleRequest([Required] string Id, [Required] string CollectedAt);

public sealed record SampleResponse(
    string Id, DateTime CollectedAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SampleStatus>))] SampleStatus Status,
    DateTime? ReceivedAt)
{
    public static SampleResponse From(Sample sample) =>
        new(sample.Id, sample.CollectedAt.UtcDateTime, sample.Status, sample.ReceivedAt?.UtcDateTime);
}

[ApiController]
[Route("samples")]
public sealed class SamplesController(SampleService samples) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SampleResponse>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(415)]
    public ActionResult<SampleResponse> Register(RegisterSampleRequest request)
    {
        ValidateId(request.Id);
        if (!TryParseCollectionTime(request.CollectedAt, out var collectedAt))
            ModelState.AddModelError("collectedAt", "Use an ISO 8601 date-time with Z or a numeric offset.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var sample = samples.Register(request.Id, collectedAt);
        if (sample is null)
            return Problem(statusCode: 409, title: "Sample ID already exists.");

        return CreatedAtAction(nameof(Get), new { id = sample.Id }, SampleResponse.From(sample));
    }

    [HttpGet("{id}")]
    [ProducesResponseType<SampleResponse>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public ActionResult<SampleResponse> Get(string id)
    {
        ValidateId(id);
        return ModelState.IsValid ? ToResponse(samples.Get(id)) : ValidationProblem(ModelState);
    }

    [HttpPost("{id}/receive")]
    [ProducesResponseType<SampleResponse>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public ActionResult<SampleResponse> Receive(string id)
    {
        ValidateId(id);
        return ModelState.IsValid ? ToResponse(samples.Receive(id)) : ValidationProblem(ModelState);
    }

    private ActionResult<SampleResponse> ToResponse(Sample? sample) =>
        sample is null ? Problem(statusCode: 404, title: "Sample not found.") : Ok(SampleResponse.From(sample));

    private void ValidateId(string id)
    {
        if (!SampleService.IsValidId(id))
            ModelState.AddModelError("id", "Use 1–64 ASCII letters, digits, hyphens, or underscores.");
    }

    private static bool TryParseCollectionTime(string value, out DateTimeOffset result)
    {
        result = default;
        var hasOffset = value.EndsWith('Z') ||
            (value.Length >= 6 && value[^6] is '+' or '-' && value[^3] == ':');
        if (!hasOffset)
            return false;

        return JsonSerializer.SerializeToElement(value).TryGetDateTimeOffset(out result);
    }
}
