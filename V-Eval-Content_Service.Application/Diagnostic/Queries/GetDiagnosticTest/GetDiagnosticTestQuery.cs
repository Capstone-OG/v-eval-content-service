using MediatR;
using Microsoft.EntityFrameworkCore;
using V_Eval_Content_Service.Application.Common.Helpers;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Common.Models;
using V_Eval_Content_Service.Application.Diagnostic.DTOs;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.Diagnostic.Queries.GetDiagnosticTest;

public record GetDiagnosticTestQuery(Guid? ExcludeExamId = null, List<Guid>? ExcludeExamIds = null)
    : IRequest<Result<DiagnosticExamDto>>;

public class GetDiagnosticTestQueryHandler : IRequestHandler<GetDiagnosticTestQuery, Result<DiagnosticExamDto>>
{
    private readonly IContentDbContext _context;

    public GetDiagnosticTestQueryHandler(IContentDbContext context)
    {
        _context = context;
    }

    public async Task<Result<DiagnosticExamDto>> Handle(
        GetDiagnosticTestQuery request,
        CancellationToken cancellationToken)
    {
        var excludedIds = new HashSet<Guid>();
        if (request.ExcludeExamId.HasValue) excludedIds.Add(request.ExcludeExamId.Value);
        if (request.ExcludeExamIds != null)
        {
            foreach (var id in request.ExcludeExamIds) excludedIds.Add(id);
        }

        // 1. Tìm toàn bộ đề thi chẩn đoán đã xuất bản (ExamCategory = "DIAGNOSTIC" && IsPublished), loại trừ đề đã làm
        var baseQuery = _context.MockExams
            .AsNoTracking()
            .Include(e => e.ExamQuestions)
                .ThenInclude(eq => eq.Question)
                    .ThenInclude(q => q.Passage)
            .Include(e => e.ExamQuestions)
                .ThenInclude(eq => eq.Question)
                    .ThenInclude(q => q.Skill)
                        .ThenInclude(s => s.Domain)
            .Where(e => e.ExamCategory == "DIAGNOSTIC" && e.IsPublished);

        var filteredQuery = excludedIds.Count > 0
            ? baseQuery.Where(e => !excludedIds.Contains(e.ExamId))
            : baseQuery;

        var candidateExams = await filteredQuery
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        MockExam? exam = candidateExams.Count > 0
            ? candidateExams[Random.Shared.Next(candidateExams.Count)]
            : null;

        // 2. Nếu có loại trừ nhưng không còn đề mới, chọn ngẫu nhiên trong toàn bộ đề DIAGNOSTIC đã xuất bản
        if (exam == null && excludedIds.Count > 0)
        {
            var allDiagExams = await baseQuery
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync(cancellationToken);
            if (allDiagExams.Count > 0)
            {
                exam = allDiagExams[Random.Shared.Next(allDiagExams.Count)];
            }
        }

        // 3. Nếu chưa có đề gắn cờ DIAGNOSTIC đã xuất bản, lấy đề đã xuất bản mới nhất làm fallback
        if (exam == null)
        {
            exam = await _context.MockExams
                .AsNoTracking()
                .Include(e => e.ExamQuestions)
                    .ThenInclude(eq => eq.Question)
                        .ThenInclude(q => q.Passage)
                .Include(e => e.ExamQuestions)
                    .ThenInclude(eq => eq.Question)
                        .ThenInclude(q => q.Skill)
                            .ThenInclude(s => s.Domain)
                .Where(e => e.IsPublished)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (exam == null)
        {
            return Result<DiagnosticExamDto>.Failure(
                Error.NotFound("Diagnostic.NotFound", "Không tìm thấy bộ đề khảo sát chẩn đoán năng lực ban đầu trong hệ thống."));
        }

        var orderedExamQuestions = exam.ExamQuestions
            .OrderBy(eq => eq.QuestionOrder)
            .Take(30)
            .ToList();

        if (orderedExamQuestions.Count == 0)
        {
            return Result<DiagnosticExamDto>.Failure(
                Error.NotFound("Diagnostic.EmptyQuestions", "Đề khảo sát chẩn đoán chưa có câu hỏi nào được gán."));
        }

        // Resolve full lineage (Chapter -> Lesson -> Pattern & Subject) for every question
        var allSkills = await _context.Skills.AsNoTracking().ToListAsync(cancellationToken);
        var skillMap = allSkills.ToDictionary(s => s.SkillId);

        DiagnosticQuestionItemDto MapQuestion(ExamQuestion eq)
        {
            var q = eq.Question;
            var domainId = q.Skill?.DomainId ?? Guid.Empty;
            var domainName = q.Skill?.Domain?.Name ?? "Chưa xác định miền";

            string chapterName = string.Empty;
            string lessonName = string.Empty;
            if (q.Skill?.ParentId.HasValue == true && skillMap.TryGetValue(q.Skill.ParentId.Value, out var parent))
            {
                if (parent.ParentId.HasValue && skillMap.TryGetValue(parent.ParentId.Value, out var grandParent))
                {
                    chapterName = grandParent.Name;
                    lessonName = parent.Name;
                }
                else
                {
                    chapterName = parent.Name;
                    lessonName = q.Skill.Name;
                }
            }

            var domainCode = SubjectTaxonomyHelper.ResolveDomainCode(domainId, domainName, chapterName, q.Skill?.Name);
            var subjectName = SubjectTaxonomyHelper.InferSubjectName(chapterName, q.Skill?.Name, domainCode);

            return new DiagnosticQuestionItemDto
            {
                QuestionId = q.QuestionId,
                QuestionNumber = eq.QuestionOrder,
                Content = q.ContentLatex,
                Options = new Dictionary<string, string>
                {
                    { "A", q.OptionA ?? string.Empty },
                    { "B", q.OptionB ?? string.Empty },
                    { "C", q.OptionC ?? string.Empty },
                    { "D", q.OptionD ?? string.Empty }
                },
                SuggestedSkillName = q.Skill?.Name ?? "Năng lực tổng hợp",
                DifficultyLevel = q.DifficultyLevel,
                SkillId = q.SkillId,
                DomainId = domainId,
                DomainName = domainName,
                DomainCode = domainCode,
                SubjectName = subjectName,
                ChapterName = chapterName,
                LessonName = lessonName
            };
        }

        var passagesList = new List<DiagnosticPassageDto>();
        var passageGroups = orderedExamQuestions
            .Where(eq => eq.Question.PassageId.HasValue)
            .GroupBy(eq => eq.Question.PassageId!.Value)
            .ToList();

        foreach (var group in passageGroups)
        {
            var firstEq = group.First();
            var passage = firstEq.Question.Passage;

            passagesList.Add(new DiagnosticPassageDto
            {
                PassageId = group.Key,
                Content = passage?.Content ?? string.Empty,
                ImageUrl = passage?.ImageUrl,
                StartQuestion = group.Min(g => g.QuestionOrder),
                EndQuestion = group.Max(g => g.QuestionOrder),
                Questions = group.Select(MapQuestion).ToList()
            });
        }

        passagesList = passagesList.OrderBy(p => p.StartQuestion).ToList();

        var singleQuestionsList = orderedExamQuestions
            .Where(eq => !eq.Question.PassageId.HasValue)
            .Select(MapQuestion)
            .ToList();

        var resultDto = new DiagnosticExamDto
        {
            ExamId = exam.ExamId,
            Title = exam.ExamCategory == "DIAGNOSTIC" ? exam.Title : "Bài Khảo Sát Đánh Giá Năng Lực Đầu Vào (30 Câu Chẩn Đoán)",
            DurationMinutes = exam.ExamCategory == "DIAGNOSTIC" ? exam.DurationMinutes : 45,
            TotalQuestions = orderedExamQuestions.Count,
            TotalPassages = passagesList.Count,
            TotalSingleQuestions = singleQuestionsList.Count,
            Passages = passagesList,
            SingleQuestions = singleQuestionsList
        };

        return Result<DiagnosticExamDto>.Success(resultDto);
    }
}
