using DbptcSpms.Api.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DbptcSpms.Tests;

public class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData(typeof(ResourceNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(BusinessRuleException), StatusCodes.Status422UnprocessableEntity)]
    [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(UnauthorizedActionException), StatusCodes.Status403Forbidden)]
    [InlineData(typeof(AuthenticationFailedException), StatusCodes.Status401Unauthorized)]
    public async Task MapsDomainExceptionsToExpectedHttpStatus(Type exceptionType, int expectedStatus)
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Test error")!;

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }
}
