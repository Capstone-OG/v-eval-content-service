using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.TextbookRevisions.Commands.RollbackTextbookRevision
{
    public record RollbackTextbookRevisionCommand(
        Guid TargetRevisionId,
        RollbackTextbookRevisionRequestDto Request,
        Guid DirectorId,
        string? DirectorNameFromAuth = null,
        bool IsDirector = true) : IRequest<Result<TextbookRevisionDto>>;

    public class RollbackTextbookRevisionCommandHandler : IRequestHandler<RollbackTextbookRevisionCommand, Result<TextbookRevisionDto>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public RollbackTextbookRevisionCommandHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<TextbookRevisionDto>> Handle(
            RollbackTextbookRevisionCommand command,
            CancellationToken cancellationToken)
        {
            if (!command.IsDirector)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Forbidden("TextbookRevision.DirectorOnly", "Chỉ Giám đốc Học thuật mới có quyền khôi phục phiên bản tài liệu cũ."));
            }

            var referenceRevision = await _repository.GetByIdAsync(command.TargetRevisionId, cancellationToken);
            if (referenceRevision == null)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.NotFound("TextbookRevision.NotFound", "Không tìm thấy phiên bản tài liệu cần khôi phục."));
            }

            var history = await _repository.GetByTargetKeyAsync(referenceRevision.SourceId, referenceRevision.TargetKey, cancellationToken);
            var currentActive = history.FirstOrDefault(r => r.IsActive && r.Status == "APPROVED");

            var restoredTheory = command.Request.UseOriginalSnapshot
                ? referenceRevision.OriginalTheory
                : referenceRevision.ProposedTheory;
            var restoredMethod = command.Request.UseOriginalSnapshot
                ? referenceRevision.OriginalMethod
                : referenceRevision.ProposedMethod;
            var restoredExercisesJson = TextbookRevisionMapper.NormalizeExercisesJson(
                command.Request.UseOriginalSnapshot
                    ? referenceRevision.OriginalExercisesJson
                    : referenceRevision.ProposedExercisesJson);

            // Lưu trữ phiên bản đang chạy hiện tại sang ARCHIVED để không bao giờ mất lịch sử
            TextbookRevisionMapper.ArchiveActiveRevisions(history);

            var now = DateTime.UtcNow;
            var directorName = !string.IsNullOrWhiteSpace(command.Request.DirectorName)
                ? command.Request.DirectorName.Trim()
                : (!string.IsNullOrWhiteSpace(command.DirectorNameFromAuth) ? command.DirectorNameFromAuth.Trim() : "Giám đốc Học thuật");

            var label = command.Request.UseOriginalSnapshot
                ? $"Khôi phục về bản gốc trước phiên bản v{referenceRevision.VersionNumber}"
                : $"Khôi phục về nội dung phiên bản v{referenceRevision.VersionNumber}";

            var newActiveVersion = new TextbookRevisionDraft
            {
                RevisionId = Guid.NewGuid(),
                SourceId = referenceRevision.SourceId,
                FileName = referenceRevision.FileName,
                SubjectCode = referenceRevision.SubjectCode,
                Grade = referenceRevision.Grade,
                ChapterTitle = referenceRevision.ChapterTitle,
                LessonTitle = referenceRevision.LessonTitle,
                PatternName = referenceRevision.PatternName,
                TargetKey = referenceRevision.TargetKey,
                SkillId = referenceRevision.SkillId,
                TargetSection = referenceRevision.TargetSection,
                VersionNumber = TextbookRevisionMapper.GetNextVersionNumber(history),
                BaselineVersionId = currentActive?.RevisionId ?? referenceRevision.RevisionId,
                OriginalTheory = currentActive?.ProposedTheory ?? referenceRevision.ProposedTheory,
                OriginalMethod = currentActive?.ProposedMethod ?? referenceRevision.ProposedMethod,
                OriginalExercisesJson = TextbookRevisionMapper.NormalizeExercisesJson(currentActive?.ProposedExercisesJson ?? referenceRevision.ProposedExercisesJson),
                ProposedTheory = restoredTheory,
                ProposedMethod = restoredMethod,
                ProposedExercisesJson = restoredExercisesJson,
                ChangeSummary = string.IsNullOrWhiteSpace(command.Request.Reason) ? label : $"{label}: {command.Request.Reason.Trim()}",
                Status = "APPROVED",
                IsActive = true,
                TeacherId = command.DirectorId == Guid.Empty ? referenceRevision.TeacherId : command.DirectorId,
                TeacherName = directorName,
                ReviewedByDirectorId = command.DirectorId == Guid.Empty ? null : command.DirectorId,
                DirectorName = directorName,
                ReviewNotes = command.Request.Reason?.Trim() ?? label,
                CreatedAt = now,
                UpdatedAt = now,
                SubmittedAt = now,
                ReviewedAt = now
            };

            await _repository.AddAsync(newActiveVersion, cancellationToken);

            if (newActiveVersion.SkillId.HasValue && newActiveVersion.SkillId.Value != Guid.Empty)
            {
                await _repository.SyncApprovedMaterialAsync(
                    newActiveVersion.SkillId.Value,
                    !string.IsNullOrWhiteSpace(newActiveVersion.PatternName) ? newActiveVersion.PatternName : newActiveVersion.LessonTitle,
                    newActiveVersion.ProposedTheory,
                    newActiveVersion.ProposedMethod,
                    cancellationToken);
            }

            await _repository.SaveChangesAsync(cancellationToken);
            return Result<TextbookRevisionDto>.Success(TextbookRevisionMapper.ToDto(newActiveVersion));
        }
    }
}

