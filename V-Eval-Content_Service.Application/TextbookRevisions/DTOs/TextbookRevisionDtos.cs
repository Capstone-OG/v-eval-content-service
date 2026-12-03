using System;

namespace V_Eval_Content_Service.Application.TextbookRevisions.DTOs
{
    public record TextbookRevisionDto(
        Guid RevisionId,
        string SourceId,
        string FileName,
        string SubjectCode,
        int Grade,
        string ChapterTitle,
        string LessonTitle,
        string PatternName,
        string TargetKey,
        Guid? SkillId,
        string TargetSection,
        int VersionNumber,
        Guid? BaselineVersionId,
        string OriginalTheory,
        string OriginalMethod,
        string ProposedTheory,
        string ProposedMethod,
        string ChangeSummary,
        string Status,
        bool IsActive,
        Guid TeacherId,
        string TeacherName,
        Guid? ReviewedByDirectorId,
        string? DirectorName,
        string? ReviewNotes,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime? SubmittedAt,
        DateTime? ReviewedAt,
        string OriginalExercisesJson = "[]",
        string ProposedExercisesJson = "[]"
    );

    public record SaveTextbookDraftRequestDto(
        string SourceId,
        string? FileName,
        string? SubjectCode,
        int Grade,
        string? ChapterTitle,
        string? LessonTitle,
        string? PatternName,
        string? TargetKey,
        Guid? SkillId,
        string? TargetSection,
        string? OriginalTheory,
        string? OriginalMethod,
        string? ProposedTheory,
        string? ProposedMethod,
        string? ChangeSummary,
        bool SubmitForReview = false,
        Guid? DraftRevisionId = null,
        string? TeacherName = null,
        string? OriginalExercisesJson = null,
        string? ProposedExercisesJson = null
    );

    public record ReviewTextbookRevisionRequestDto(
        string Decision,
        string? ReviewNotes = null,
        string? DirectorName = null
    );

    public record RollbackTextbookRevisionRequestDto(
        string? Reason = null,
        bool UseOriginalSnapshot = false,
        string? DirectorName = null
    );
}

