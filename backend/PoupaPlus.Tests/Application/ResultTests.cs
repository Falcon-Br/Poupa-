using PoupaPlus.Application.Common;

namespace PoupaPlus.Tests.Application;

public sealed class ResultTests
{
    [Fact]
    public void Success_ExposesValueWithoutAnError()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Equal(ApplicationError.None, result.Error);
    }

    [Fact]
    public void Failure_ExposesExpectedErrorAndNoValue()
    {
        var error = new ApplicationError("account.not_found", "Account was not found.", ApplicationErrorType.NotFound);
        var result = Result<int>.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
