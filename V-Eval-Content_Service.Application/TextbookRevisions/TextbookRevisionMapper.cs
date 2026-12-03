using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.TextbookRevisions
{
    internal static class TextbookRevisionMapper
    {
        public static string BuildTargetKey(string? chapterTitle, string? lessonTitle, string? patternName, string? explicitKey = null)
        {
            if (!string.IsNullOrWhiteSpace(explicitKey))
            {
                return explicitKey.Trim().ToLowerInvariant();
            }

            static string Clean(string? input)
            {
                if (string.IsNullOrWhiteSpace(input)) return string.Empty;
                var collapsed = Regex.Replace(input.Trim(), @"\s+", " ");
                return collapsed.ToLowerInvariant();
            }

            return $"{Clean(chapterTitle)}||{Clean(lessonTitle)}||{Clean(patternName)}";
        }

        public static string NormalizeSection(string? raw)
        {
            var upper = (raw ?? string.Empty).Trim().ToUpperInvariant();
            return upper switch
            {
                "METHOD" => "METHOD",
                "EXERCISES" or "QUESTIONS" => "EXERCISES",
                "BOTH" => "BOTH",
                "ALL" => "ALL",
                _ => "THEORY"
            };
        }

        public static string NormalizeExercisesJson(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "[]";
            return raw.Trim();
        }

        public static int GetNextVersionNumber(
            IEnumerable<TextbookRevisionDraft> existingForTarget,
            Guid? excludeRevisionId = null)
        {
            var approvedOrArchived = existingForTarget
                .Where(x => (!excludeRevisionId.HasValue || x.RevisionId != excludeRevisionId.Value)
                            && (string.Equals(x.Status, "APPROVED", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(x.Status, "ARCHIVED", StringComparison.OrdinalIgnoreCase)));
            var maxVer = approvedOrArchived.Any()
                ? approvedOrArchived.Max(x => x.VersionNumber)
                : 0;
            return Math.Max(1, maxVer + 1);
        }

        public static void ArchiveActiveRevisions(
            IEnumerable<TextbookRevisionDraft> revisions,
            Guid? excludeRevisionId = null)
        {
            foreach (var item in revisions)
            {
                if (excludeRevisionId.HasValue && item.RevisionId == excludeRevisionId.Value) continue;
                if (item.IsActive || string.Equals(item.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
                {
                    item.Status = "ARCHIVED";
                    item.IsActive = false;
                    item.UpdatedAt = DateTime.UtcNow;
                }
            }
        }

        public static TextbookRevisionDto ToDto(TextbookRevisionDraft e) => new(
            e.RevisionId,
            e.SourceId,
            e.FileName,
            e.SubjectCode,
            e.Grade,
            e.ChapterTitle,
            e.LessonTitle,
            e.PatternName,
            e.TargetKey,
            e.SkillId,
            e.TargetSection,
            e.VersionNumber,
            e.BaselineVersionId,
            e.OriginalTheory,
            e.OriginalMethod,
            e.ProposedTheory,
            e.ProposedMethod,
            e.ChangeSummary,
            e.Status,
            e.IsActive,
            e.TeacherId,
            e.TeacherName,
            e.ReviewedByDirectorId,
            e.DirectorName,
            e.ReviewNotes,
            e.CreatedAt,
            e.UpdatedAt,
            e.SubmittedAt,
            e.ReviewedAt,
            NormalizeExercisesJson(e.OriginalExercisesJson),
            NormalizeExercisesJson(e.ProposedExercisesJson)
        );
    }
}
