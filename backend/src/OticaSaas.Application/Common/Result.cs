namespace OticaSaas.Application.Common;

public class Result
{
    public bool IsSuccess { get; private set; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; private set; }
    public List<string>? Errors { get; private set; }

    protected Result()
    {
    }

    protected Result(bool isSuccess, string? error, List<string>? errors)
    {
        IsSuccess = isSuccess;
        Error = error;
        Errors = errors;
    }

    public static Result Success() => new Result(true, null, null);
    public static Result Failure(string error) => new Result(false, error, null);
    public static Result Failure(List<string> errors) => new Result(false, null, errors);
}

public class Result<T> : Result
{
    public T? Value { get; private set; }

    protected Result(T? value, bool isSuccess, string? error, List<string>? errors)
        : base(isSuccess, error, errors)
    {
        Value = value;
    }

    public static Result<T> Success(T value) => new Result<T>(value, true, null, null);
    public static new Result<T> Failure(string error) => new Result<T>(default, false, error, null);
    public static new Result<T> Failure(List<string> errors) => new Result<T>(default, false, null, errors);
}
