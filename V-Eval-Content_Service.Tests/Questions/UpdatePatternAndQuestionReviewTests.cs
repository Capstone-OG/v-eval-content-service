using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.Curriculum.Commands.UpdatePattern;
using V_Eval_Content_Service.Application.Curriculum.DTOs;
using V_Eval_Content_Service.Application.Questions.Commands.UpdateQuestion;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.ReviewTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Domain.Entities;
using Xunit;

namespace V_Eval_Content_Service.Tests.Questions;

public class UpdatePatternAndQuestionReviewTests
{
    [Fact]
    public async Task UpdatePattern_WhenPatternIdIsEmpty_ShouldReturnValidationError()
    {
        var dbMock = new Mock<IContentDbContext>();
        var loggerMock = new Mock<ILogger<UpdatePatternCommandHandler>>();
        var handler = new UpdatePatternCommandHandler(dbMock.Object, loggerMock.Object);

        var res = await handler.Handle(
            new UpdatePatternCommand(Guid.Empty, new UpdateCurriculumPatternDto { Name = "Test" }),
            CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("Curriculum.InvalidPatternId");
    }

    [Fact]
    public void UpdatePatternCommand_DeterministicKeyHash_ShouldBeStableForSameRawKey()
    {
        var dto = new UpdateCurriculumPatternDto { Name = "Dạng 1" };
        var c1 = new UpdatePatternCommand("PAT_MATH_01", dto);
        var c2 = new UpdatePatternCommand("pat_math_01", dto);

        c1.PatternId.Should().NotBe(Guid.Empty);
        c1.PatternId.Should().Be(c2.PatternId);
    }

    [Fact]
    public void UpdateQuestionValidator_ValidPayload_ShouldPass()
    {
        var validator = new UpdateQuestionCommandValidator();
        var cmd = new UpdateQuestionCommand(
            QuestionId: Guid.NewGuid(),
            SkillId: Guid.NewGuid(),
            PassageId: null,
            DifficultyLevel: 3,
            ContentLatex: "Tìm cực trị của hàm số $y = x^3 - 3x$.",
            OptionA: "x = 1",
            OptionB: "x = -1",
            OptionC: "x = 1 và x = -1",
            OptionD: "Không có cực trị",
            CorrectOption: 'C',
            Explanation: "Đạo hàm $y' = 3x^2 - 3 = 0 \\Leftrightarrow x = \\pm 1$.",
            ItemDiscriminationA: 1.45);

        var result = validator.Validate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0.10, 'A')]   // ItemDiscriminationA < 0.35
    [InlineData(3.00, 'A')]   // ItemDiscriminationA > 2.50
    [InlineData(1.20, 'E')]   // Invalid CorrectOption
    public void UpdateQuestionValidator_InvalidIrtOrOption_ShouldFail(double discriminationA, char correctOption)
    {
        var validator = new UpdateQuestionCommandValidator();
        var cmd = new UpdateQuestionCommand(
            QuestionId: Guid.NewGuid(),
            SkillId: Guid.NewGuid(),
            PassageId: null,
            DifficultyLevel: 3,
            ContentLatex: "Nội dung câu hỏi",
            OptionA: "A",
            OptionB: "B",
            OptionC: "C",
            OptionD: "D",
            CorrectOption: correctOption,
            Explanation: null,
            ItemDiscriminationA: discriminationA);

        var result = validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ReviewRevision_WhenNotDirector_ShouldReturnForbidden()
    {
        var repoMock = new Mock<ITextbookRevisionRepository>();
        var handler = new ReviewTextbookRevisionCommandHandler(repoMock.Object);

        var res = await handler.Handle(
            new ReviewTextbookRevisionCommand(
                Guid.NewGuid(),
                new ReviewTextbookRevisionRequestDto("APPROVED", "OK", null),
                Guid.NewGuid(),
                IsDirector: false),
            CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("TextbookRevision.DirectorOnly");
    }

    [Fact]
    public async Task ReviewRevision_WhenRejectingWithoutNotes_ShouldReturnValidationError()
    {
        var revisionId = Guid.NewGuid();
        var repoMock = new Mock<ITextbookRevisionRepository>();
        repoMock.Setup(r => r.GetByIdAsync(revisionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TextbookRevisionDraft { RevisionId = revisionId, Status = "PENDING", VersionNumber = 1 });

        var handler = new ReviewTextbookRevisionCommandHandler(repoMock.Object);
        var res = await handler.Handle(
            new ReviewTextbookRevisionCommand(
                revisionId,
                new ReviewTextbookRevisionRequestDto("REJECTED", "   ", "Director"),
                Guid.NewGuid(),
                IsDirector: true),
            CancellationToken.None);

        res.IsSuccess.Should().BeFalse();
        res.Error.Code.Should().Be("TextbookRevision.NotesRequired");
    }
}
