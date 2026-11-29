using System;
using System.Collections.Generic;
using System.Linq;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.Common.Helpers;

/// <summary>
/// Pure helper methods for milestone quiz and official mock exam loading over gRPC.
/// </summary>
public static class MilestoneQuizHelper
{
    /// <summary>
    /// Parses a non-empty GUID string; returns null for blank or Guid.Empty inputs
    /// so sentinel empty GUIDs do not trigger skill-scoped filtering.
    /// </summary>
    public static Guid? ParseNonEmptyGuid(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty ? parsed : null;
    }

    /// <summary>
    /// Extracts questions from an official exam in deterministic QuestionOrder without shuffling.
    /// </summary>
    public static List<Question> SelectOrderedExamQuestions(
        IEnumerable<ExamQuestion> examQuestions,
        ISet<Guid> seenIds)
    {
        var ordered = new List<Question>();
        foreach (var eq in examQuestions.OrderBy(e => e.QuestionOrder))
        {
            if (eq.Question != null && seenIds.Add(eq.Question.QuestionId))
            {
                ordered.Add(eq.Question);
            }
        }

        return ordered;
    }

    /// <summary>
    /// Uses the exam's configured duration when available instead of synthesizing count * 2.
    /// </summary>
    public static int ResolveDurationMinutes(int? examDurationMinutes, int questionCount)
    {
        if (examDurationMinutes.HasValue && examDurationMinutes.Value > 0)
        {
            return examDurationMinutes.Value;
        }

        return Math.Max(10, questionCount * 2);
    }
}

