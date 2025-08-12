using FluentAssertions;
using GapInMyResume.API.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace GapInMyResume.API.Tests.Services
{
    public class UsageMonitoringServiceTests
    {
        private readonly Mock<ILogger<UsageMonitoringService>> _mockLogger;
        private readonly UsageMonitoringService _service;

        public UsageMonitoringServiceTests()
        {
            _mockLogger = new Mock<ILogger<UsageMonitoringService>>();
            _service = new UsageMonitoringService(_mockLogger.Object);
        }

        [Fact]
        public void TrackRequest_WithinLimits_UpdatesStats()
        {
            // Arrange
            var responseSize = 1024L; // 1KB
            var processingTime = TimeSpan.FromMilliseconds(100);

            // Act
            _service.TrackRequest(responseSize, processingTime);

            // Assert
            var stats = _service.GetCurrentUsage();
            stats.RequestCount.Should().Be(1);
            stats.BandwidthUsed.Should().Be(responseSize);
        }

        [Fact]
        public void TrackRequest_NearingLimits_LogsWarning()
        {
            // Arrange
            var largeResponseSize = 140 * 1024 * 1024L; // 140MB (close to 165MB limit)

            // Act
            _service.TrackRequest(largeResponseSize);

            // Assert
            _service.IsNearingLimits().Should().BeTrue();
        }

        [Fact]
        public void TrackRequest_SlowRequest_LogsWarning()
        {
            // Arrange
            var slowProcessingTime = TimeSpan.FromSeconds(6); // > 5 seconds

            // Act
            _service.TrackRequest(1024, slowProcessingTime);

            // Assert
            // Verify that warning was logged for slow request
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Slow request detected")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void GetCurrentUsage_ReturnsCorrectStats()
        {
            // Arrange
            _service.TrackRequest(1024);
            _service.TrackRequest(2048);

            // Act
            var stats = _service.GetCurrentUsage();

            // Assert
            stats.RequestCount.Should().Be(2);
            stats.BandwidthUsed.Should().Be(3072);
            stats.BandwidthLimit.Should().Be(165 * 1024 * 1024);
            stats.BandwidthPercentage.Should().BeApproximately(0.0018, 0.001);
        }

        [Fact]
        public void LogStartupInfo_LogsCorrectMessage()
        {
            // Act
            _service.LogStartupInfo();

            // Assert
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Usage Monitoring Service initialized")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}