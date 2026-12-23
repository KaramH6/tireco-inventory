using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TireCo.Core.Exceptions;

namespace TireCo.Api.Auth;

// One place that turns domain exceptions into RFC 9457 Problem Details.
public class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            NotFoundException => (404, "Not found"),
            ConflictException => (409, "Conflict"),
            BusinessRuleException => (400, "Request rejected"),
            UnauthorizedException => (401, "Unauthorized"),
            ForbiddenException => (403, "Forbidden"),
            DbUpdateConcurrencyException => (409, "Stock changed, try again"),
            // Two people saved at the same moment and the database refused the second: 2601/2627 duplicate value, 547 foreign key.
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 547 } } => (409, "Conflict"),
            _ => (0, ""),
        };
        if (status == 0) return false;

        http.Response.StatusCode = status;
        ProblemDetails body = ex is BusinessRuleException { Field: { } field }
            ? new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [ex.Message] })
            : new() { Detail = ex is DbUpdateException ? "Another change was saved first. Try again." : ex.Message };
        body.Status = status;
        body.Title = title;
        return await problems.TryWriteAsync(new() { HttpContext = http, ProblemDetails = body, Exception = ex });
    }
}
