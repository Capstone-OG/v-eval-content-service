using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.TextbookRevisions.Commands.SaveTextbookDraft
{
    public record SaveTextbookDraftCommand(
        SaveTextbookDraftRequestDto Request,
        Guid TeacherId,
        string? TeacherNameFromAuth = null,
        bool IsStudentOnly = false) : IRequest<Result<TextbookRevisionDto>>;

    public class SaveTextbookDraftCommandHandler : IRequestHandler<SaveTextbookDraftCommand, Result<TextbookRevisionDto>>
    {
        private readonly ITextbookRevisionRepository _repository;

        public SaveTextbookDraftCommandHandler(ITextbookRevisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<TextbookRevisionDto>> Handle(
            SaveTextbookDraftCommand command,
            CancellationToken cancellationToken)
        {
            if (command.IsStudentOnly)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Forbidden("TextbookRevision.Forbidden", "Học sinh không có quyền tạo bản nháp chỉnh sửa tài liệu."));
            }

            if (command.TeacherId == Guid.Empty)
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Unauthorized("TextbookRevision.Unauthorized", "Không xác định được danh tính giảng viên tạo bản nháp."));
            }

            var req = command.Request;
            if (string.IsNullOrWhiteSpace(req.SourceId))
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Validation("TextbookRevision.SourceRequired", "Mã tài liệu SGK (SourceId) không được để trống."));
            }

            var sourceId = req.SourceId.Trim();
            var targetKey = TextbookRevisionMapper.BuildTargetKey(req.ChapterTitle, req.LessonTitle, req.PatternName, req.TargetKey);
            if (string.IsNullOrWhiteSpace(targetKey.Replace("|", string.Empty)))
            {
                return Result<TextbookRevisionDto>.Failure(
                    Error.Validation("TextbookRevision.TargetRequired", "Chưa xác định được bài học hoặc dạng bài cần đề xuất chỉnh sửa."));
            }

            var history = await _repository.GetByTargetKeyAsync(sourceId, targetKey, cancellationToken);
            var activeBaseline = history.FirstOrDefault(r => r.IsActive && r.Status == "APPROVED");

            TextbookRevisionDraft? existingDraft = null;
            if (req.DraftRevisionId.HasValue && req.DraftRevisionId.Value != Guid.Empty)
            {
                existingDraft = await _repository.GetByIdAsync(req.DraftRevisionId.Value, cancellationToken);
                if (existingDraft != null && existingDraft.TeacherId != command.TeacherId)
                {
                    return Result<TextbookRevisionDto>.Failure(
                        Error.Forbidden("TextbookRevision.Forbidden", "Bạn không có quyền chỉnh sửa bản nháp của giảng viên khác."));
                }
                if (existingDraft != null && existingDraft.Status is not ("DRAFT" or "REJECTED"))
                {
                    return Result<TextbookRevisionDto>.Failure(
                        Error.Conflict("TextbookRevision.Locked", "Bản đề xuất này đã gửi duyệt hoặc đã được phê duyệt, không thể sửa đè."));
                }
            }
            else
            {
                existingDraft = await _repository.GetTeacherDraftAsync(command.TeacherId, sourceId, targetKey, cancellationToken);
            }

            var now = DateTime.UtcNow;
            var teacherName = !string.IsNullOrWhiteSpace(req.TeacherName)
                ? req.TeacherName.Trim()
                : (!string.IsNullOrWhiteSpace(command.TeacherNameFromAuth) ? command.TeacherNameFromAuth.Trim() : "Giảng viên");

            var proposedTheory = req.ProposedTheory ?? string.Empty;
            var proposedMethod = req.ProposedMethod ?? string.Empty;
            var originalTheory = req.OriginalTheory ?? activeBaseline?.ProposedTheory ?? string.Empty;
            var originalMethod = req.OriginalMethod ?? activeBaseline?.ProposedMethod ?? string.Empty;
            var originalExercisesJson = TextbookRevisionMapper.NormalizeExercisesJson(
                req.OriginalExercisesJson ?? activeBaseline?.ProposedExercisesJson);
            var proposedExercisesJson = req.ProposedExercisesJson != null
                ? TextbookRevisionMapper.NormalizeExercisesJson(req.ProposedExercisesJson)
                : TextbookRevisionMapper.NormalizeExercisesJson(existingDraft?.ProposedExercisesJson ?? originalExercisesJson);

            if (existingDraft == null)
            {
                existingDraft = new TextbookRevisionDraft
                {
                    RevisionId = Guid.NewGuid(),
                    SourceId = sourceId,
                    FileName = (req.FileName ?? string.Empty).Trim(),
                    SubjectCode = (req.SubjectCode ?? string.Empty).Trim(),
                    Grade = req.Grade > 0 ? req.Grade : 12,
                    ChapterTitle = (req.ChapterTitle ?? string.Empty).Trim(),
                    LessonTitle = (req.LessonTitle ?? string.Empty).Trim(),
                    PatternName = (req.PatternName ?? string.Empty).Trim(),
                    TargetKey = targetKey,
                    SkillId = req.SkillId,
                    TargetSection = TextbookRevisionMapper.NormalizeSection(req.TargetSection),
                    VersionNumber = TextbookRevisionMapper.GetNextVersionNumber(history),
                    BaselineVersionId = activeBaseline?.RevisionId,
                    OriginalTheory = originalTheory,
                    OriginalMethod = originalMethod,
                    OriginalExercisesJson = originalExercisesJson,
                    ProposedTheory = proposedTheory,
                    ProposedMethod = proposedMethod,
                    ProposedExercisesJson = proposedExercisesJson,
                    ChangeSummary = (req.ChangeSummary ?? string.Empty).Trim(),
                    Status = req.SubmitForReview ? "PENDING_REVIEW" : "DRAFT",
                    IsActive = false,
                    TeacherId = command.TeacherId,
                    TeacherName = teacherName,
                    CreatedAt = now,
                    UpdatedAt = now,
                    SubmittedAt = req.SubmitForReview ? now : null
                };
                await _repository.AddAsync(existingDraft, cancellationToken);
            }
            else
            {
                existingDraft.TargetSection = TextbookRevisionMapper.NormalizeSection(req.TargetSection);
                if (req.SkillId.HasValue && req.SkillId.Value != Guid.Empty)
                {
                    existingDraft.SkillId = req.SkillId;
                }
                if (!string.IsNullOrEmpty(originalTheory)) existingDraft.OriginalTheory = originalTheory;
                if (!string.IsNullOrEmpty(originalMethod)) existingDraft.OriginalMethod = originalMethod;
                if (!string.IsNullOrWhiteSpace(req.OriginalExercisesJson)) existingDraft.OriginalExercisesJson = originalExercisesJson;
                existingDraft.ProposedTheory = proposedTheory;
                existingDraft.ProposedMethod = proposedMethod;
                if (req.ProposedExercisesJson != null) existingDraft.ProposedExercisesJson = proposedExercisesJson;
                existingDraft.ChangeSummary = (req.ChangeSummary ?? existingDraft.ChangeSummary ?? string.Empty).Trim();
                existingDraft.TeacherName = teacherName;
                existingDraft.UpdatedAt = now;
                if (req.SubmitForReview)
                {
                    existingDraft.Status = "PENDING_REVIEW";
                    existingDraft.SubmittedAt = now;
                    existingDraft.ReviewNotes = null;
                }
                else
                {
                    existingDraft.Status = "DRAFT";
                }
            }

            await _repository.SaveChangesAsync(cancellationToken);
            return Result<TextbookRevisionDto>.Success(TextbookRevisionMapper.ToDto(existingDraft));
        }
    }
}

