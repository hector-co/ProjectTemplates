using LanguageExt.Common;

namespace Shared.Domain;

public static class DomainErrors
{
    public static Error NotFound(string objectName, int id = 0)
    {
        return Error.New(Common.NotFound, $"{objectName} no encontrado(a){(id == 0 ? "." : $" - Id: {id}.")}");
    }

    public static Error InvalidOperation(string objectName, string message = "")
    {
        return Error.New(Common.InvalidOperation, $"Operación no válida en {objectName}{(string.IsNullOrEmpty(message) ? "." : $" - {message}")}");
    }

    public static Error Forbidden(string objectName, string message = "")
    {
        return Error.New(Common.Forbidden, $"Acceso denegado a {objectName}{(string.IsNullOrEmpty(message) ? "." : $" - {message}")}");
    }

    public class Common
    {
        public const int NotFound = 101;
        public const int InvalidOperation = 102;
        public const int InternalError = 103;
        public const int Forbidden = 104;
    }

    public class Auth
    {
        public static class Users
        {
            public const int DuplicatedUserName = 1101;
            public const int DuplicatedEmail = 1102;
            public const int PasswordError = 1103;
        }
    }
}
