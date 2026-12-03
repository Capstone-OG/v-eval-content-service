using System;

namespace V_Eval_Content_Service.Domain.Entities
{
    /// <summary>
    /// Lưu bản nháp đề xuất chỉnh sửa SGK từ Giáo viên và lịch sử các phiên bản đã được Giám đốc Học thuật phê duyệt / lưu trữ.
    /// Bản cũ khi bị thay thế sẽ chuyển sang trạng thái ARCHIVED (IsActive = false) chứ không bị xóa mất.
    /// </summary>
    public class TextbookRevisionDraft
    {
        public Guid RevisionId { get; set; } = Guid.NewGuid();
        public string SourceId { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string SubjectCode { get; set; } = string.Empty;
        public int Grade { get; set; }
        public string ChapterTitle { get; set; } = string.Empty;
        public string LessonTitle { get; set; } = string.Empty;
        public string PatternName { get; set; } = string.Empty;
        public string TargetKey { get; set; } = string.Empty;
        public Guid? SkillId { get; set; }

        /// <summary>THEORY | METHOD | EXERCISES | BOTH | ALL</summary>
        public string TargetSection { get; set; } = "THEORY";

        public int VersionNumber { get; set; } = 1;
        public Guid? BaselineVersionId { get; set; }

        // Snapshot toàn bộ nội dung bản trước đó (giữ nguyên làm đối chiếu / khôi phục)
        public string OriginalTheory { get; set; } = string.Empty;
        public string OriginalMethod { get; set; } = string.Empty;
        public string OriginalExercisesJson { get; set; } = "[]";

        // Nội dung bản mới đề xuất / đã phê duyệt
        public string ProposedTheory { get; set; } = string.Empty;
        public string ProposedMethod { get; set; } = string.Empty;
        public string ProposedExercisesJson { get; set; } = "[]";

        public string ChangeSummary { get; set; } = string.Empty;

        /// <summary>DRAFT | PENDING_REVIEW | APPROVED | ARCHIVED | REJECTED</summary>
        public string Status { get; set; } = "DRAFT";
        public bool IsActive { get; set; } = false;

        public Guid TeacherId { get; set; }
        public string TeacherName { get; set; } = string.Empty;

        public Guid? ReviewedByDirectorId { get; set; }
        public string? DirectorName { get; set; }
        public string? ReviewNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}

