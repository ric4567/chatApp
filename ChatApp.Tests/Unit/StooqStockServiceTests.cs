using FluentAssertions;
using Xunit;

namespace ChatApp.Tests.Unit;

public class StooqStockServiceTests
{
    [Fact]
    public void IsStockCommand_ShouldReturnTrue_WhenContentStartsWithStockCommand()
    {
        var content = "/stock=msft.us";

        var result = SendMessageCommandHandlerTests.IsStockCommand(content);

        result.Should().BeTrue();
    }

    [Fact]
    public void IsStockCommand_ShouldReturnFalse_WhenContentDoesNotStartWithStockCommand()
    {
        var content = "Hello world";

        var result = SendMessageCommandHandlerTests.IsStockCommand(content);

        result.Should().BeFalse();
    }

    [Fact]
    public void ExtractStockCode_ShouldReturnStockCode_WhenValidCommand()
    {
        var content = "/stock=msft.us";

        var result = SendMessageCommandHandlerTests.ExtractStockCode(content);

        result.Should().Be("msft.us");
    }

    [Fact]
    public void ExtractStockCode_ShouldReturnEmpty_WhenInvalidCommand()
    {
        var content = "Hello world";

        var result = SendMessageCommandHandlerTests.ExtractStockCode(content);

        result.Should().BeEmpty();
    }
}