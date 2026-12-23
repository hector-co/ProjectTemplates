namespace Shared.Infrastructure.DataAccess;

public class DataAccessException : Exception
{
    public DataAccessException(string code)
    {
        Code = code;
    }

    public DataAccessException(string code, string? message) : base(message)
    {
        Code = code;
    }

    public DataAccessException(string code, string? message, Exception? innerException) : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
