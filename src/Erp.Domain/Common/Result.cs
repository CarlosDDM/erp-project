namespace Erp.Domain.Common;

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }
    public ErrorType ErrorType { get; }

    protected Result(bool success, string error, ErrorType errorType = ErrorType.Validation)
    {
        IsSuccess = success;
        Error = error;
        ErrorType = errorType;
    }

    public static Result Ok() => new(true, string.Empty);
    public static Result Fail(string error, ErrorType errorType = ErrorType.Validation) => new(false, error, errorType);
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(bool success, T? value, string error, ErrorType errorType = ErrorType.Validation) : base(success, error, errorType)
    {
        Value = value;
    }

    public static Result<T> Ok(T value) => new(true, value, string.Empty);
    public static new Result<T> Fail(string error, ErrorType errorType = ErrorType.Validation) => new(false, default, error, errorType);
}
