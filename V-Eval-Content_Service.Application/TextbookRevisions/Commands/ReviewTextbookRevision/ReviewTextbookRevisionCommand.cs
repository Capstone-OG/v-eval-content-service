using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;

namespace V_Eval_Content_Service.Application.TextbookRevisions.Commands.ReviewTextbookRevision
{
    public record ReviewTextbookRevisionCommand(
        Guid RevisionId,
        ReviewTextbookRevisionRequestDto Request,
        Guid DirectorId,
        string? DirectorNameFromAuth = null,
        bool IsDirector = true) : IRequest<Result<TextbookRevisionDto>>;

    public class ReviewTextbookRevisionCommandHandler : IRequestHandler<ReviewTextbookRevisionCommand, Result<TextbookRevisionDto>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public ReviewTextbookRevisionCommandHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<TextbookRevisionDto>> Handle(
            ReviewTextbookRevisionCommand command,
            CancellationToken cancellationToken)
        {
            if (!command.IsDirector)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Forbidden("TextbookRevision.DirectorOnly", "Chỉ Giám đốc Học thuật mới có quyền phê duyệt hoặc từ chối chỉnh sửa tài liệu."));
            }

            var target = await _repository.GetByIdAsync(command.RevisionId, cancellationToken);
            if (target == null)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.NotFound("TextbookRevision.NotFound", "Không tìm thấy đề xuất chỉnh sửa tài liệu."));
            }

            var decision = (command.Request.Decision ?? string.Empty).Trim().ToUpperInvariant();
            if (decision is not ("APPROVED" or "REJECTED"))
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Validation("TextbookRevision.InvalidDecision", "Quyết định phải là 'APPROVED' hoặc 'REJECTED'."));
            }

            if (target.Status is "APPROVED" or "ARCHIVED")
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Conflict("TextbookRevision.AlreadyReviewed", $"Phiên bản v{target.VersionNumber} đã ở trạng thái '{target.Status}'."));
            }

            var reviewNotes = command.Request.ReviewNotes?.Trim();
            if (decision == "REJECTED" && string.IsNullOrWhiteSpace(reviewNotes))
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Validation("TextbookRevision.NotesRequired", "Vui lòng nhập lý do khi từ chối đề xuất chỉnh sửa."));
            }

            var now = DateTime.UtcNow;
            var directorName = !string.IsNullOrWhiteSpace(command.Request.DirectorName)
                ? command.Request.DirectorName.Trim()
                : (!string.IsNullOrWhiteSpace(command.DirectorNameFromAuth) ? command.DirectorNameFromAuth.Trim() : "Giám đốc Học thuật");

            target.ReviewedByDirectorId = command.DirectorId == Guid.Empty ? null : command.DirectorId;
            target.DirectorName = directorName;
            target.ReviewNotes = reviewNotes;
            target.ReviewedAt = now;
            target.UpdatedAt = now;

            if (decision == "APPROVED")
            {
                // Bảo toàn toàn bộ các phiên bản cũ trong DB bằng cách chuyển sang ARCHIVED thay vì xóa
                var history = await _repository.GetByTargetKeyAsync(target.SourceId, target.TargetKey, cancellationToken);
                TextbookRevisionMapper.ArchiveActiveRevisions(history, excludeRevisionId: target.RevisionId);

                target.VersionNumber = TextbookRevisionMapper.GetNextVersionNumber(history, excludeRevisionId: target.RevisionId);
                target.Status = "APPROVED";
                target.IsActive = true;

                if (target.SkillId.HasValue && target.SkillId.Value != Guid.Empty)
                {
                    await _repository.SyncApprovedMaterialAsync(
                        target.SkillId.Value,
                        !string.IsNullOrWhiteSpace(target.PatternName) ? target.PatternName : target.LessonTitle,
                        target.ProposedTheory,
                        target.ProposedMethod,
                        cancellationToken);
                }
            }
            else
            {
                target.Status = "REJECTED";
                target.IsActive = false;
            }

            await _repository.SaveChangesAsync(cancellationToken);
            return Result<TextbookRevisionDto>.Success(TextbookRevisionMapper.ToDto(target));
        }
    }
}
