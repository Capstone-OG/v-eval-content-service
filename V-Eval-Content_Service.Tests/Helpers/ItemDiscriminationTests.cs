using System;
using V_Eval_Content_Service.Application.Questions.Commands.CreateQuestion;
using V_Eval_Content_Service.Application.Questions.Commands.UpdateQuestion;
using V_Eval_Content_Service.Domain.Constants;
using V_Eval_Content_Service.Domain.Entities;
using Xunit;

namespace V_Eval_Content_Service.Tests.Helpers;

public class ItemDiscriminationTests
{
    [Theory]
    [InlineData(null, "LOW", 0.65)]
    [InlineData(null, "STANDARD", 1.20)]
    [InlineData(null, "HIGH", 1.55)]
    [InlineData(null, "VERY_HIGH", 1.85)]
    [InlineData(0.20, "STANDARD", 0.35)]
    [InlineData(3.80, "HIGH", 2.50)]
    [InlineData(1.426, null, 1.43)]
    [InlineData(-1.0, null, 1.20)]
    public void Resolve_NormalizesTierAndManualBounds(double? rawValue, string? tier, double expected)
    {
        var actual = ItemDiscrimination.Resolve(rawValue, tier);
        Assert.Equal(expected, actual, 2);
    }

    [Theory]
    [InlineData(0.65, "LOW")]
    [InlineData(1.20, "STANDARD")]
    [InlineData(1.55, "HIGH")]
    [InlineData(1.85, "VERY_HIGH")]
    public void ResolveTier_MapsAnchorsBackToExpectedTiers(double a, string expectedTier)
    {
        Assert.Equal(expectedTier, ItemDiscrimination.ResolveTier(a));
    }

    [Fact]
    public void QuestionEntity_DefaultsToStandardDiscrimination()
    {
        var q = new Question();
        Assert.Equal(1.20, q.ItemDiscriminationA, 2);
        Assert.Null(q.DiscriminationReason);
    }

    [Fact]
    public void Validators_EnforceManualRange035To250()
    {
        var createValidator = new CreateQuestionCommandValidator();
        var validCreate = new CreateQuestionCommand(
            Guid.NewGuid(), null, 3, "Hỏi $x$", "A", "B", "C", "D", 'A', null, 1.85, "VERY_HIGH", "Bẫy đạo hàm");
        var tooLowCreate = validCreate with { ItemDiscriminationA = 0.25 };
        var tooHighCreate = validCreate with { ItemDiscriminationA = 2.60 };
        var omittedCreate = validCreate with { ItemDiscriminationA = null };

        Assert.True(createValidator.Validate(validCreate).IsValid);
        Assert.True(createValidator.Validate(omittedCreate).IsValid);
        Assert.False(createValidator.Validate(tooLowCreate).IsValid);
        Assert.False(createValidator.Validate(tooHighCreate).IsValid);

        var updateValidator = new UpdateQuestionCommandValidator();
        var validUpdate = new UpdateQuestionCommand(
            Guid.NewGuid(), Guid.NewGuid(), null, 3, "Hỏi $x$", "A", "B", "C", "D", 'A', null, 0.35, "LOW", "Cơ bản");
        var tooLowUpdate = validUpdate with { ItemDiscriminationA = 0.30 };
        var tooHighUpdate = validUpdate with { ItemDiscriminationA = 2.51 };

        Assert.True(updateValidator.Validate(validUpdate).IsValid);
        Assert.False(updateValidator.Validate(tooLowUpdate).IsValid);
        Assert.False(updateValidator.Validate(tooHighUpdate).IsValid);
    }
}
