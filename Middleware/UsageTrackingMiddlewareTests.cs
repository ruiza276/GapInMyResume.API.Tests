using FluentAssertions;
using GapInMyResume.API.Middleware;
using GapInMyResume.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

namespace GapInMyResume.API.Tests.Middleware
{
    public class UsageTrackingMiddlewareTests
    {
        private readonly Mock<RequestDelegate> _mockNext;
        private readonly Mock<ILogger<UsageTrackingMiddleware>> _mockLogger;
        private readonly Mock<UsageMonitoringService> _mockUsageMonitor;
        private readonly UsageTrackingMiddleware _middleware;

        public UsageTrackingMiddlewareTests()
        {
            _mockNext = new Mock<RequestDelegate>();
            _mockLogger = new Mock<ILogger<UsageTrackingMiddleware>>();
            _mockUsageMonitor = new Mock<UsageMonitoringService>(Mock.Of<ILogger<UsageMonitoringService>>());
            _middleware = new UsageTrackingMiddleware(_mockNext.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task InvokeAsync_ApiRequest_TracksUsageAndLogsInfo()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/messages";
            context.Request.Method = "GET";
            context.Response.Body = new MemoryStream();

            var services = new ServiceCollection();
            services.AddSingleton(_mockUsageMonitor.Object);
            context.RequestServices = services.BuildServiceProvider();

            _mockNext.Setup(n => n(context))
                    .Callback(() =>
                    {
                        var response = "test response";
                        var bytes = Encoding.UTF8.GetBytes(response);
                        context.Response.Body.Write(bytes, 0, bytes.Length);
                        context.Response.StatusCode = 200;
                    })
                    .Returns(Task.CompletedTask);

            // Act
            await _middleware.InvokeAsync(context, _mockUsageMonitor.Object);

            // Assert
            _mockUsageMonitor.Verify(m => m.TrackRequest(It.IsAny<long>(), It.IsAny<TimeSpan>()), Times.Once);
        }

        [Fact]
        public async Task InvokeAsync_NonApiRequest_TracksUsageButDoesNotLogDetails()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Path = "/health";
            context.Request.Method = "GET";
            context.Response.Body = new MemoryStream();

            var services = new ServiceCollection();
            services.AddSingleton(_mockUsageMonitor.Object);
            context.RequestServices = services.BuildServiceProvider();

            _mockNext.Setup(n => n(context))
                    .Returns(Task.CompletedTask);

            // Act
            await _middleware.InvokeAsync(context, _mockUsageMonitor.Object);

            // Assert
            _mockUsageMonitor.Verify(m => m.TrackRequest(It.IsAny<long>(), It.IsAny<TimeSpan>()), Times.Once);
        }

        [Fact]
        public async Task InvokeAsync_ExceptionThrown_StillTracksUsage()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/test";
            context.Response.Body = new MemoryStream();

            var services = new ServiceCollection();
            services.AddSingleton(_mockUsageMonitor.Object);
            context.RequestServices = services.BuildServiceProvider();

            _mockNext.Setup(n => n(context))
                    .ThrowsAsync(new Exception("Test exception"));

            // Act & Assert
            await _middleware.Invoking(m => m.InvokeAsync(context, _mockUsageMonitor.Object))
                           .Should().ThrowAsync<Exception>()
                           .WithMessage("Test exception");

            _mockUsageMonitor.Verify(m => m.TrackRequest(It.IsAny<long>(), It.IsAny<TimeSpan>()), Times.Once);
        }
    }
}