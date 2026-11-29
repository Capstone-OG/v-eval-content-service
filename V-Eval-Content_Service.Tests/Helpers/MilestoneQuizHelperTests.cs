using System;
using System.Collections.Generic;
using System.Linq;
using V_Eval_Content_Service.Application.Common.Helpers;
using V_Eval_Content_Service.Domain.Entities;
using Xunit;

namespace V_Eval_Content_Service.Tests.Helpers;

public class MilestoneQuizHelperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("not-a-guid")]
    public void ParseNonEmptyGuid_ReturnsNullForEmptyOrInvalidValues(string? raw)
    {
        Assert.Null(MilestoneQuizHelper.ParseNonEmptyGuid(raw));
    }

    [Fact]
    public void ParseNonEmptyGuid_ReturnsGuidForValidNonEmptyValue()
    {
        var expected = Guid.Parse("77777777-7777-7777-7777-000000000001");
        Assert.Equal(expected, MilestoneQuizHelper.ParseNonEmptyGuid(expected.ToString()));
    }

    [Fact]
    public void SelectOrderedExamQuestions_PreservesExactQuestionOrderWithoutShuffling()
    {
        var examQuestions = Enumerable.Range(1, 120)
            .Reverse()
            .Select(order => new ExamQuestion
            {
                QuestionOrder = order,
                Question = new Question
                {
                    QuestionId = Guid.NewGuid(),
                    ContentLatex = $"Câu {order}"
                }
            })
            .ToList();

        var seen = new HashSet<Guid>();
        var result = MilestoneQuizHelper.SelectOrderedExamQuestions(examQuestions, seen);

        Assert.Equal(120, result.Count);
        Assert.Equal("Câu 1", result[0].ContentLatex);
        Assert.Equal("Câu 60", result[59].ContentLatex);
        Assert.Equal("Câu 120", result[119].ContentLatex);
    }

    [Theory]
    [InlineData(150, 120, 150)]
    [InlineData(90, 60, 90)]
    [InlineData(0, 15, 30)]
    [InlineData(null, 5, 10)]
    public void ResolveDurationMinutes_UsesExamDurationWhenPositive(int? examDuration, int count, int expected)
    {
        Assert.Equal(expected, MilestoneQuizHelper.ResolveDurationMinutes(examDuration, count));
    }
}

