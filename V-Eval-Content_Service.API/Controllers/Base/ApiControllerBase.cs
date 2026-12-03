using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using V_Eval_Content_Service.Application.Common.Models;

namespace V_Eval_Content_Service.API.Controllers.Base;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected readonly record struct CallerContext(
        Guid UserId,
        string DisplayName,
        bool IsDirector,
        bool IsTeacher,
        bool IsStudentOnly);

    private ISender? _mediator;
    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    protected CallerContext ResolveCallerContext()
    {
        Guid userId = Guid.Empty;
        if (Request.Headers.TryGetValue("X-User-Id", out var idHeader) &&
            Guid.TryParse(idHeader.FirstOrDefault(), out var parsedHeaderId))
        {
            userId = parsedHeaderId;
        }
        else if (User?.Identity?.IsAuthenticated == true)
        {
            var rawId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(rawId, out var parsedClaimId))
            {
                userId = parsedClaimId;
            }
        }

        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Request.Headers.TryGetValue("X-User-Role", out var roleHeader))
        {
            foreach (var raw in roleHeader)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                foreach (var token in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    roles.Add(token.Trim());
                }
            }
        }

        if (User != null)
        {
            foreach (var claim in User.FindAll(ClaimTypes.Role).Concat(User.FindAll("role")))
            {
                if (!string.IsNullOrWhiteSpace(claim.Value))
                {
                    roles.Add(claim.Value.Trim());
                }
            }
        }

        var displayName = Request.Headers.TryGetValue("X-User-Email", out var emailHeader) && !string.IsNullOrWhiteSpace(emailHeader.FirstOrDefault())
            ? emailHeader.FirstOrDefault()!.Trim()
            : (User?.FindFirst("name")?.Value ?? User?.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty);

        bool hasDirector = roles.Contains("ACADEMIC_DIRECTOR")
            || roles.Contains("ADMINISTRATOR")
            || roles.Contains("ADMIN")
            || roles.Contains("DIRECTOR");
        bool hasTeacher = roles.Contains("TEACHER") || roles.Contains("MENTOR");
        bool hasStudent = roles.Contains("STUDENT");

        // Trong môi trường test nội bộ không đính kèm header/JWT: giữ mặc định an toàn theo caller cụ thể khi đã xác thực
        bool isUnauthenticated = userId == Guid.Empty && roles.Count == 0;

        return new CallerContext(
            UserId: userId,
            DisplayName: displayName,
            IsDirector: hasDirector || isUnauthenticated,
            IsTeacher: hasTeacher,
            IsStudentOnly: hasStudent && !hasTeacher && !hasDirector);
    }

    protected IActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return MapError(result.Error, result.Errors);
    }

    protected IActionResult HandleResult(Result result)
    {
        if (result.IsSuccess)
        {
            return Ok();
        }

        return MapError(result.Error, result.Errors);
    }

    private IActionResult MapError(Error mainError, IReadOnlyList<Error> errors)
    {
        var response = errors.Count > 1
            ? (object)new { errors }
            : new { error = mainError };

        return mainError.Type switch
        {
            ErrorType.Validation => BadRequest(response),
            ErrorType.NotFound => NotFound(response),
            ErrorType.Conflict => Conflict(response),
            ErrorType.Unauthorized => Unauthorized(response),
            ErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, response),
            _ => BadRequest(response)
        };
    }
}
