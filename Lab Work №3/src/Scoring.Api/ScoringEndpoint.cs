namespace Scoring.Api;

public static class ScoringEndpoint
{
    public static async Task<IResult> RequestAsync(
        long requestId, long participantId, RequestScoringService service, CancellationToken cancellationToken)
    {
        if (requestId <= 0 || participantId <= 0)
            return Results.BadRequest(new { error = "Identifiers must be positive." });

        var result = await service.ExecuteAsync(requestId, participantId, cancellationToken);
        if (result is null)
            return Results.NotFound(new { error = "The participant was not found in this request." });

        return Results.Json(result, statusCode: result.Outcome == StartOutcome.Created
            ? StatusCodes.Status201Created
            : StatusCodes.Status200OK);
    }
}
