using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;

namespace V_Eval_Content_Service.Application.TextbookRevisions.Commands.SubmitTextbookRevision
{
    public record SubmitTextbookRevisionCommand(
        Guid RevisionId,
        Guid TeacherId,
        string? ChangeSummary = null) : IRequest<Result<TextbookRevisionDto>>;

    public class SubmitTextbookRevisionCommandHandler : IRequestHandler<SubmitTextbookRevisionCommand, Result<TextbookRevisionDto>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public SubmitTextbookRevisionCommandHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<TextbookRevisionDto>> Handle(
            SubmitTextbookRevisionCommand command,
            CancellationToken cancellationToken)
        {
            if (command.RevisionId == Guid.Empty)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Validation("TextbookRevision.InvalidId", "Mã bản nháp không hợp lệ."));
            }

            var draft = await _repository.GetByIdAsync(command.RevisionId, cancellationToken);
            if (draft == null)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.NotFound("TextbookRevision.NotFound", "Không tìm thấy bản nháp đề xuất chỉnh sửa."));
            }

            if (command.TeacherId != Guid.Empty && draft.TeacherId != command.TeacherId)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Forbidden("TextbookRevision.Forbidden", "Bạn chỉ được gửi duyệt bản nháp do chính mình tạo."));
            }

            if (draft.Status is not ("DRAFT" or "REJECTED"))
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Conflict("TextbookRevision.InvalidTransition", $"Bản đề xuất đang ở trạng thái '{draft.Status}', không thể gửi duyệt lại."));
            }

            if (!string.IsNullOrWhiteSpace(command.ChangeSummary))
            {
                draft.ChangeSummary = command.ChangeSummary.Trim();
            }

            draft.Status = "PENDING_REVIEW";
            draft.SubmittedAt = DateTime.UtcNow;
            draft.UpdatedAt = DateTime.UtcNow;
            draft.ReviewNotes = null;

            await _repository.SaveChangesAsync(cancellationToken);
            return Result<TextbookRevisionDto>.Success(TextbookRevisionMapper.ToDto(draft));
        }
    }
}

