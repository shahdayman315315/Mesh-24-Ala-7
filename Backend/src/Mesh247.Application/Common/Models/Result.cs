namespace Mesh247.Application.Common.Models;

public class Result
{
    protected Result(
        bool isSuccess,
        int statusCode,
        string? errorTitle = null,
        string? errorDetail = null,
        IDictionary<string, string[]>? validationErrors = null)
    {
        IsSuccess = isSuccess;
        StatusCode = statusCode;
        ErrorTitle = errorTitle;
        ErrorDetail = errorDetail;
        ValidationErrors = validationErrors;
    }

    public bool IsSuccess { get; }

    public int StatusCode { get; }

    public string? ErrorTitle { get; }

    public string? ErrorDetail { get; }

    public IDictionary<string, string[]>? ValidationErrors { get; }

    public static Result Success(int statusCode = 204) =>
        new(true, statusCode);

    public static Result Failure(string errorTitle, string errorDetail, int statusCode) =>
        new(false, statusCode, errorTitle, errorDetail);

    public static Result ValidationFailure(IDictionary<string, string[]> validationErrors) =>
        new(
            false,
            400,
            "One or more validation errors occurred.",
            "Please review the validation errors and try again.",
            validationErrors);
}

public sealed class Result<T> : Result
{
    private Result(
        bool isSuccess,
        int statusCode,
        T? data = default,
        string? errorTitle = null,
        string? errorDetail = null,
        IDictionary<string, string[]>? validationErrors = null)
        : base(isSuccess, statusCode, errorTitle, errorDetail, validationErrors)
    {
        Data = data;
    }

    public T? Data { get; }

    public static Result<T> Success(T data, int statusCode = 200) =>
        new(true, statusCode, data);

    public new static Result<T> Failure(string errorTitle, string errorDetail, int statusCode) =>
        new(false, statusCode, default, errorTitle, errorDetail);

    public new static Result<T> ValidationFailure(IDictionary<string, string[]> validationErrors) =>
        new(
            false,
            400,
            default,
            "One or more validation errors occurred.",
            "Please review the validation errors and try again.",
            validationErrors);
}
