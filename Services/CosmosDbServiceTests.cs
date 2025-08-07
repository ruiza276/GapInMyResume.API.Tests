using FluentAssertions;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
using GapInMyResume.API.Tests.Helpers;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;

namespace GapInMyResume.API.Tests.Services
{
    public class CosmosDbServiceTests
    {
        private readonly Mock<CosmosClient> _mockCosmosClient;
        private readonly Mock<Container> _mockTimelineContainer;
        private readonly Mock<Container> _mockMessagesContainer;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<ILogger<CosmosDbService>> _mockLogger;
        private readonly CosmosDbService _service;

        public CosmosDbServiceTests()
        {
            _mockCosmosClient = new Mock<CosmosClient>();
            _mockTimelineContainer = new Mock<Container>();
            _mockMessagesContainer = new Mock<Container>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockLogger = new Mock<ILogger<CosmosDbService>>();

            // Setup configuration
            _mockConfiguration.Setup(c => c["CosmosDb:DatabaseName"]).Returns("GapResumeDB");
            _mockConfiguration.Setup(c => c["CosmosDb:TimelineContainer"]).Returns("TimelineItems");
            _mockConfiguration.Setup(c => c["CosmosDb:MessagesContainer"]).Returns("Messages");

            // Setup cosmos client to return containers
            _mockCosmosClient.Setup(c => c.GetContainer("GapResumeDB", "TimelineItems"))
                           .Returns(_mockTimelineContainer.Object);
            _mockCosmosClient.Setup(c => c.GetContainer("GapResumeDB", "Messages"))
                           .Returns(_mockMessagesContainer.Object);

            _service = new CosmosDbService(_mockCosmosClient.Object, _mockConfiguration.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task CreateMessageAsync_ValidMessage_ReturnsCreatedMessage()
        {
            // Arrange
            var testMessage = TestHelpers.CreateTestVisitorMessage();
            var mockResponse = new Mock<ItemResponse<VisitorMessage>>();
            mockResponse.Setup(r => r.Resource).Returns(testMessage);

            _mockMessagesContainer.Setup(c => c.CreateItemAsync(
                It.IsAny<VisitorMessage>(),
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await _service.CreateMessageAsync(testMessage);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(testMessage.Id);
            result.Name.Should().Be(testMessage.Name);
            result.Email.Should().Be(testMessage.Email);
            result.Message.Should().Be(testMessage.Message);
        }

        [Fact]
        public async Task GetTimelineItemAsync_ExistingId_ReturnsTimelineItem()
        {
            // Arrange
            var testItem = TestHelpers.CreateTestTimelineItem();
            var mockResponse = new Mock<ItemResponse<TimelineItem>>();
            mockResponse.Setup(r => r.Resource).Returns(testItem);

            _mockTimelineContainer.Setup(c => c.ReadItemAsync<TimelineItem>(
                testItem.Id,
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await _service.GetTimelineItemAsync(testItem.Id);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be(testItem.Id);
            result.Title.Should().Be(testItem.Title);
        }

        [Fact]
        public async Task GetTimelineItemAsync_NonExistentId_ReturnsNull()
        {
            // Arrange
            var nonExistentId = "non-existent-id";
            var cosmosException = new CosmosException("Not found", HttpStatusCode.NotFound, 0, "activityId", 1.0);

            _mockTimelineContainer.Setup(c => c.ReadItemAsync<TimelineItem>(
                nonExistentId,
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ThrowsAsync(cosmosException);

            // Act
            var result = await _service.GetTimelineItemAsync(nonExistentId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task CreateTimelineItemAsync_ValidItem_ReturnsCreatedItem()
        {
            // Arrange
            var testItem = TestHelpers.CreateTestTimelineItem();
            var mockResponse = new Mock<ItemResponse<TimelineItem>>();
            mockResponse.Setup(r => r.Resource).Returns(testItem);

            _mockTimelineContainer.Setup(c => c.CreateItemAsync(
                It.IsAny<TimelineItem>(),
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await _service.CreateTimelineItemAsync(testItem);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(testItem.Id);
            result.Title.Should().Be(testItem.Title);
        }

        [Fact]
        public async Task DeleteTimelineItemAsync_ExistingId_ReturnsTrue()
        {
            // Arrange
            var testId = "existing-id";
            var mockResponse = new Mock<ItemResponse<TimelineItem>>();

            _mockTimelineContainer.Setup(c => c.DeleteItemAsync<TimelineItem>(
                testId,
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await _service.DeleteTimelineItemAsync(testId);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task DeleteTimelineItemAsync_NonExistentId_ReturnsFalse()
        {
            // Arrange
            var nonExistentId = "non-existent-id";
            var cosmosException = new CosmosException("Not found", HttpStatusCode.NotFound, 0, "activityId", 1.0);

            _mockTimelineContainer.Setup(c => c.DeleteItemAsync<TimelineItem>(
                nonExistentId,
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ThrowsAsync(cosmosException);

            // Act
            var result = await _service.DeleteTimelineItemAsync(nonExistentId);

            // Assert
            result.Should().BeFalse();
        }
    }
}