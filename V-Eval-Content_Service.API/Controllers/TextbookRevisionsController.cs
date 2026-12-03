using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using V_Eval_Content_Service.API.Caching;
using V_Eval_Content_Service.API.Controllers.Base;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.ReviewTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.RollbackTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.SaveTextbookDraft;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.SubmitTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Application.TextbookRevisions.Queries;

namespace V_Eval_Content_Service.API.Controllers;

/// <summary>
/// Quản lý bản nháp chỉnh sửa Sách Giáo Khoa từ Giảng viên & Phê duyệt / Lưu trữ lịch sử phiên bản của Giám đốc Học thuật
/// </summary>
[Route("api/content/textbook-revisions")]
public class TextbookRevisionsController : ApiControllerBase
{
    private readonly IMemoryCache _cache;

    public TextbookRevisionsController(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <summary>
    /// Lấy danh sách các phiên bản đã được Giám đốc Học thuật phê duyệt & đang hiệu lực cho một cuốn SGK
    /// </summary>
    [HttpGet("active")]
    [ProducesResponseType(typeof(IReadOnlyList<TextbookRevisionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveBySource([FromQuery] string sourceId, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetActiveTextbookRevisionsQuery(sourceId), ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Giảng viên xem tất cả bản nháp và lịch sử đề xuất chỉnh sửa tài liệu của chính mình
    /// </summary>
    [HttpGet("my-drafts")]
    [ProducesResponseType(typeof(IReadOnlyList<TextbookRevisionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyDrafts([FromQuery] string? sourceId = null, CancellationToken ct = default)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(new GetMyTextbookDraftsQuery(caller.UserId, sourceId), ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Giám đốc Học thuật xem hàng đợi đề xuất chỉnh sửa từ Giảng viên (PENDING_REVIEW / ALL / APPROVED / ARCHIVED / REJECTED)
    /// </summary>
    [HttpGet("queue")]
    [ProducesResponseType(typeof(IReadOnlyList<TextbookRevisionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetQueue(
        [FromQuery] string? sourceId = null,
        [FromQuery] string? status = "PENDING_REVIEW",
        CancellationToken ct = default)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(new GetPendingTextbookRevisionsQuery(sourceId, status, caller.IsDirector), ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Xem toàn bộ lịch sử phiên bản (v1, v2, v3... ARCHIVED & APPROVED) của một bài học / dạng bài trong SGK
    /// </summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(IReadOnlyList<TextbookRevisionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] string sourceId,
        [FromQuery] string targetKey,
        CancellationToken ct = default)
    {
        var result = await Mediator.Send(new GetTextbookRevisionHistoryQuery(sourceId, targetKey), ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Giảng viên tạo mới hoặc cập nhật bản nháp chỉnh sửa SGK (không đụng bản chính thức; tuỳ chọn gửi duyệt ngay)
    /// </summary>
    [HttpPost("draft")]
    [ProducesResponseType(typeof(TextbookRevisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SaveDraft([FromBody] SaveTextbookDraftRequestDto request, CancellationToken ct)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(
            new SaveTextbookDraftCommand(
                Request: request,
                TeacherId: caller.UserId,
                TeacherNameFromAuth: caller.DisplayName,
                IsStudentOnly: caller.IsStudentOnly),
            ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Giảng viên gửi bản nháp DRAFT (hoặc bản từng bị REJECTED) lên Giám đốc Học thuật duyệt
    /// </summary>
    [HttpPost("{revisionId:guid}/submit")]
    [ProducesResponseType(typeof(TextbookRevisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitDraft(
        [FromRoute] Guid revisionId,
        [FromBody] SubmitBody? body = null,
        CancellationToken ct = default)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(new SubmitTextbookRevisionCommand(revisionId, caller.UserId, body?.ChangeSummary), ct);
        return HandleResult(result);
    }

    /// <summary>
    /// Giám đốc Học thuật phê duyệt (APPROVED: lưu bản cũ vào ARCHIVED, kích hoạt bản mới) hoặc từ chối (REJECTED)
    /// </summary>
    [HttpPost("{revisionId:guid}/review")]
    [ProducesResponseType(typeof(TextbookRevisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewRevision(
        [FromRoute] Guid revisionId,
        [FromBody] ReviewTextbookRevisionRequestDto request,
        CancellationToken ct)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(
            new ReviewTextbookRevisionCommand(
                RevisionId: revisionId,
                Request: request,
                DirectorId: caller.UserId,
                DirectorNameFromAuth: caller.DisplayName,
                IsDirector: caller.IsDirector),
            ct);
        if (result.IsSuccess)
        {
            ContentCacheKeys.InvalidateCatalog(_cache);
        }
        return HandleResult(result);
    }

    /// <summary>
    /// Giám đốc Học thuật khôi phục nội dung về một phiên bản ARCHIVED trước đó (hoặc bản gốc ban đầu) mà không xóa bản hiện tại
    /// </summary>
    [HttpPost("{revisionId:guid}/rollback")]
    [ProducesResponseType(typeof(TextbookRevisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RollbackRevision(
        [FromRoute] Guid revisionId,
        [FromBody] RollbackTextbookRevisionRequestDto? request = null,
        CancellationToken ct = default)
    {
        var caller = ResolveCallerContext();
        var result = await Mediator.Send(
            new RollbackTextbookRevisionCommand(
                TargetRevisionId: revisionId,
                Request: request ?? new RollbackTextbookRevisionRequestDto(),
                DirectorId: caller.UserId,
                DirectorNameFromAuth: caller.DisplayName,
                IsDirector: caller.IsDirector),
            ct);
        if (result.IsSuccess)
        {
            ContentCacheKeys.InvalidateCatalog(_cache);
        }
        return HandleResult(result);
    }

    public record SubmitBody(string? ChangeSummary);
}

