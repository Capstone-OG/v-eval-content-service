using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;

namespace V_Eval_Content_Service.Application.TextbookRevisions.Queries
{
    public record GetActiveTextbookRevisionsQuery(string SourceId) : IRequest<Result<IReadOnlyList<TextbookRevisionDto>>>;

    public class GetActiveTextbookRevisionsQueryHandler
        : IRequestHandler<GetActiveTextbookRevisionsQuery, Result<IReadOnlyList<TextbookRevisionDto>>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public GetActiveTextbookRevisionsQueryHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<IReadOnlyList<TextbookRevisionDto>>> Handle(
            GetActiveTextbookRevisionsQuery request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.SourceId))
            {
                return Result<IReadOnlyList<TextbookRevisionDto>>.Success(Array.Empty<TextbookRevisionDto>());
            }

            var list = await _repository.GetActiveApprovedBySourceAsync(request.SourceId.Trim(), cancellationToken);
            return Result<IReadOnlyList<TextbookRevisionDto>>.Success(list.Select(TextbookRevisionMapper.ToDto).ToList());
        }
    }

    public record GetMyTextbookDraftsQuery(Guid TeacherId, string? SourceId = null) : IRequest<Result<IReadOnlyList<TextbookRevisionDto>>>;

    public class GetMyTextbookDraftsQueryHandler
        : IRequestHandler<GetMyTextbookDraftsQuery, Result<IReadOnlyList<TextbookRevisionDto>>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public GetMyTextbookDraftsQueryHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<IReadOnlyList<TextbookRevisionDto>>> Handle(
            GetMyTextbookDraftsQuery request,
            CancellationToken cancellationToken)
        {
            if (request.TeacherId == Guid.Empty)
            {
                return Result<IReadOnlyList<TextbookRevisionDto>>.Failure(
                    Error.Unauthorized("TextbookRevision.Unauthorized", "Không xác định được danh tính giảng viên."));
            }

            var list = await _repository.GetByTeacherAsync(request.TeacherId, request.SourceId?.Trim(), cancellationToken);
            return Result<IReadOnlyList<TextbookRevisionDto>>.Success(list.Select(TextbookRevisionMapper.ToDto).ToList());
        }
    }

    public record GetPendingTextbookRevisionsQuery(
        string? SourceId = null,
        string? Status = "PENDING_REVIEW",
        bool IsDirector = true) : IRequest<Result<IReadOnlyList<TextbookRevisionDto>>>;

    public class GetPendingTextbookRevisionsQueryHandler
        : IRequestHandler<GetPendingTextbookRevisionsQuery, Result<IReadOnlyList<TextbookRevisionDto>>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public GetPendingTextbookRevisionsQueryHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<IReadOnlyList<TextbookRevisionDto>>> Handle(
            GetPendingTextbookRevisionsQuery request,
            CancellationToken cancellationToken)
        {
            if (!request.IsDirector)
            {
                return Result<IReadOnlyList<TextbookRevisionDto>>.Failure(
                    Error.Forbidden("TextbookRevision.DirectorOnly", "Chỉ Giám đốc Học thuật mới có quyền xem hàng đợi phê duyệt tài liệu."));
            }

            var list = await _repository.GetQueueAsync(request.SourceId?.Trim(), request.Status, cancellationToken);
            return Result<IReadOnlyList<TextbookRevisionDto>>.Success(list.Select(TextbookRevisionMapper.ToDto).ToList());
        }
    }

    public record GetTextbookRevisionHistoryQuery(string SourceId, string TargetKey) : IRequest<Result<IReadOnlyList<TextbookRevisionDto>>>;

    public class GetTextbookRevisionHistoryQueryHandler
        : IRequestHandler<GetTextbookRevisionHistoryQuery, Result<IReadOnlyList<TextbookRevisionDto>>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public GetTextbookRevisionHistoryQueryHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<IReadOnlyList<TextbookRevisionDto>>> Handle(
            GetTextbookRevisionHistoryQuery request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.SourceId) || string.IsNullOrWhiteSpace(request.TargetKey))
            {
                return Result<IReadOnlyList<TextbookRevisionDto>>.Success(Array.Empty<TextbookRevisionDto>());
            }

            var list = await _repository.GetByTargetKeyAsync(
                request.SourceId.Trim(),
                request.TargetKey.Trim().ToLowerInvariant(),
                cancellationToken);
            return Result<IReadOnlyList<TextbookRevisionDto>>.Success(list.Select(TextbookRevisionMapper.ToDto).ToList());
        }
    }
}

