using LanguageExt;
using Microsoft.AspNetCore.Http;
using Shared.Domain;
using System.Net;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace Shared.Application;

public static class ResponseExtensions
{
    private static readonly JsonSerializerOptions jsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static IResult ToIResult<TValue>(this Fin<TValue> result, HttpStatusCode errorStatusCode = HttpStatusCode.BadRequest)
    {
        return result.Match<IResult>(
            _ => TypedResults.NoContent(),
            error =>
            {
                if (error.Code == DomainErrors.Common.NotFound)
                {
                    errorStatusCode = HttpStatusCode.NotFound;
                }
                else if (error.Code == DomainErrors.Common.Forbidden)
                {
                    errorStatusCode = HttpStatusCode.Forbidden;
                }
                var result = JsonSerializer.Serialize(error, jsonSerializerOptions);
                return TypedResults.Content(result, "application/json", statusCode: (int)errorStatusCode);
            });
    }

    public static async Task<IResult> ToIResult<TValue>(this Fin<TValue> result, Func<TValue, Task<IResult>> success, HttpStatusCode errorStatusCode = HttpStatusCode.BadRequest)
    {
        return await result.Match<Task<IResult>>(
            async value => await success(value),
            error =>
            {
                if (error.Code == DomainErrors.Common.NotFound)
                {
                    errorStatusCode = HttpStatusCode.NotFound;
                }
                else if (error.Code == DomainErrors.Common.Forbidden)
                {
                    errorStatusCode = HttpStatusCode.Forbidden;
                }
                var result = JsonSerializer.Serialize(error, jsonSerializerOptions);
                return Task.FromResult(TypedResults.Content(result, "application/json", statusCode: (int)errorStatusCode) as IResult);
            });
    }
}