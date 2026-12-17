namespace TireCo.Core.Exceptions;

// Each exception maps to one HTTP status in the API's exception handler.
public class NotFoundException(string message) : Exception(message);                       // 404
public class ConflictException(string message) : Exception(message);                       // 409
public class UnauthorizedException(string message) : Exception(message);                   // 401
public class ForbiddenException(string message) : Exception(message);                      // 403
// Field names the request field at fault, so the app can show the message under it.
public class BusinessRuleException(string message, string? field = null) : Exception(message)  // 400
{
    public string? Field { get; } = field;
}
