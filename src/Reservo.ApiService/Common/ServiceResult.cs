using System.Diagnostics.CodeAnalysis;

namespace Reservo.ApiService.Common;

public enum ErrorKind
{
    Validation,
    NotFound,
    Forbidden,
    Conflict
}

/// <summary>Erreur métier, indépendante de HTTP. Traduite en ProblemDetails par <see cref="ResultHttpExtensions"/>.</summary>
public sealed record ServiceError(ErrorKind Kind, string Message, IDictionary<string, string[]>? Fields = null)
{
    public static ServiceError Validation(IDictionary<string, string[]> fields) =>
        new(ErrorKind.Validation, "La requête contient des erreurs.", fields);

    public static ServiceError Validation(string field, string message) =>
        new(ErrorKind.Validation, message, new Dictionary<string, string[]> { [field] = [message] });

    public static ServiceError NotFound(string message) => new(ErrorKind.NotFound, message);

    public static ServiceError Forbidden(string message) => new(ErrorKind.Forbidden, message);

    public static ServiceError Conflict(string message) => new(ErrorKind.Conflict, message);
}

public sealed class ServiceResult<T>
{
    private ServiceResult(T? value, ServiceError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ServiceError? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator ServiceResult<T>(T value) => new(value, null);

    public static implicit operator ServiceResult<T>(ServiceError error) => new(default, error);
}

public static class ResultHttpExtensions
{
    public static IResult ToProblem(this ServiceError error) => error.Kind switch
    {
        ErrorKind.Validation when error.Fields is not null =>
            Results.ValidationProblem(error.Fields, detail: error.Message),
        ErrorKind.Validation =>
            Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Requête invalide", detail: error.Message),
        ErrorKind.NotFound =>
            Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Introuvable", detail: error.Message),
        ErrorKind.Forbidden =>
            Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Accès refusé", detail: error.Message),
        ErrorKind.Conflict =>
            Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflit", detail: error.Message),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Kind, null)
    };
}
