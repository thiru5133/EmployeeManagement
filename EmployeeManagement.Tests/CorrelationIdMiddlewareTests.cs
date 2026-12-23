using EmployeeManagement.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeManagement.Tests
{
    public class CorrelationIdMiddlewareTests
    {
        [Fact]
        public async Task InvokeAsync_UsesIncomingHeaderWhenProvided()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "req-12345";
            var nextCalled = false;

            var middleware = new CorrelationIdMiddleware(_ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, NullLogger<CorrelationIdMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            Assert.True(nextCalled);
            Assert.Equal("req-12345", context.Items[CorrelationIdMiddleware.HeaderName]);
        }

        [Fact]
        public async Task InvokeAsync_GeneratesCorrelationIdWhenMissing()
        {
            // Arrange
            var context = new DefaultHttpContext();
            var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, NullLogger<CorrelationIdMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            var correlationId = Assert.IsType<string>(context.Items[CorrelationIdMiddleware.HeaderName]);
            Assert.False(string.IsNullOrWhiteSpace(correlationId));
        }
    }
}
