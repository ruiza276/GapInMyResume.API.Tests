using FluentAssertions;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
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
        public async Task GetTimelineItemsAsync_ReturnsOrderedItems()
        {
            // Arrange
            var timelineItems = new List<TimelineItem>
            {
                CreateTestTimelineItem("Item 1", DateTime.UtcNow.AddDays(-1)),
                CreateTestTimelineItem("Item 2", DateTime.UtcNow),
                CreateTestTimelineItem("Item 3", DateTime.UtcNow.AddDays(-2))
            };

            var mockFeedIterator = new Mock<FeedIterator<TimelineItem>>();
            var mockFeedResponse = new Mock<FeedResponse<TimelineItem>>();

            mockFeedResponse.Setup(r => r.GetEnumerator()).Returns(timelineItems.GetEnumerator());
            mockFeedResponse.Setup(r => r.RequestCharge).Returns(2.5);

            mockFeedIterator.SetupSequence(i => i.HasMoreResults)
                          .Returns(true)
                          .Returns(false);

            mockFeedIterator.Setup(i => i.ReadNextAsync(default))
                          .ReturnsAsync(mockFeedResponse.Object);

            _mockTimelineContainer.Setup(c => c.GetItemQueryIterator<TimelineItem>(
                It.IsAny<QueryDefinition>(),
                It.IsAny<string>(),
                It.IsAny<QueryRequestOptions>()))
                .Returns(mockFeedIterator.Object);

            // Act
            var result = await _service.GetTimelineItemsAsync();

            // Assert
            result.Should().HaveCount(3);
            result.Should().ContainSingle(item => item.Title == "Item 1");
        }

        [Fact]
        public async Task GetTimelineItemsByDateAsync_FiltersCorrectly()
        {
            // Arrange
            var targetDate = new DateTime(2024, 1, 15);
            var matchingItem = CreateTestTimelineItem("Matching Item", targetDate);
            var items = new List<TimelineItem> { matchingItem };

            var mockFeedIterator = new Mock<FeedIterator<TimelineItem>>();
            var mockFeedResponse = new Mock<FeedResponse<TimelineItem>>();

            mockFeedResponse.Setup(r => r.GetEnumerator()).Returns(items.GetEnumerator());
            mockFeedResponse.Setup(r => r.RequestCharge).Returns(1.5);

            mockFeedIterator.SetupSequence(i => i.HasMoreResults)
                          .Returns(true)
                          .Returns(false);

            mockFeedIterator.Setup(i => i.ReadNextAsync(default))
                          .ReturnsAsync(mockFeedResponse.Object);

            _mockTimelineContainer.Setup(c => c.GetItemQueryIterator<TimelineItem>(
                It.Is<QueryDefinition>(q => q.QueryText.Contains("STARTSWITH")),
                It.IsAny<string>(),
                It.IsAny<QueryRequestOptions>()))
                .Returns(mockFeedIterator.Object);

            // Act
            var result = await _service.GetTimelineItemsByDateAsync(targetDate);

            // Assert
            result.Should().HaveCount(1);
            result.First().Title.Should().Be("Matching Item");
        }

        [Fact]
        public async Task CreateMessageAsync_ValidMessage_ReturnsCreatedMessage()
        {
            // Arrange
            var testMessage = CreateTestVisitorMessage();
            var mockResponse = new Mock<ItemResponse<VisitorMessage>>();
            mockResponse.Setup(r => r.Resource).Returns(testMessage);
            mockResponse.Setup(r => r.RequestCharge).Returns(5.0);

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
        }

        [Fact]
        public async Task UpdateTimelineItemAsync_ExistingItem_ReturnsUpdatedItem()
        {
            // Arrange
            var itemId = "existing-id";
            var updatedItem = CreateTestTimelineItem("Updated Item");
            updatedItem.Id = itemId;

            var mockResponse = new Mock<ItemResponse<TimelineItem>>();
            mockResponse.Setup(r => r.Resource).Returns(updatedItem);
            mockResponse.Setup(r => r.RequestCharge).Returns(3.0);

            _mockTimelineContainer.Setup(c => c.UpsertItemAsync(
                It.IsAny<TimelineItem>(),
                It.IsAny<PartitionKey>(),
                It.IsAny<ItemRequestOptions>(),
                It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse.Object);

            // Act
            var result = await _service.UpdateTimelineItemAsync(itemId, updatedItem);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be(itemId);
            result.Title.Should().Be("Updated Item");
        }

        [Fact]
        public async Task GetMessagesAsync_HandlesEmptyResult()
        {
            // Arrange
            var emptyItems = new List<VisitorMessage>();

            var mockFeedIterator = new Mock<FeedIterator<VisitorMessage>>();
            var mockFeedResponse = new Mock<FeedResponse<VisitorMessage>>();

            mockFeedResponse.Setup(r => r.GetEnumerator()).Returns(emptyItems.GetEnumerator());
            mockFeedResponse.Setup(r => r.RequestCharge).Returns(1.0);

            mockFeedIterator.SetupSequence(i => i.HasMoreResults)
                          .Returns(true)
                          .Returns(false);

            mockFeedIterator.Setup(i => i.ReadNextAsync(default))
                          .ReturnsAsync(mockFeedResponse.Object);

            _mockMessagesContainer.Setup(c => c.GetItemQueryIterator<VisitorMessage>(
                It.IsAny<QueryDefinition>(),
                It.IsAny<string>(),
                It.IsAny<QueryRequestOptions>()))
                .Returns(mockFeedIterator.Object);

            // Act
            var result = await _service.GetMessagesAsync();

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetTimelineItemsAsync_HandlesCosmosException()
        {
            // Arrange
            _mockTimelineContainer.Setup(c => c.GetItemQueryIterator<TimelineItem>(
                It.IsAny<QueryDefinition>(),
                It.IsAny<string>(),
                It.IsAny<QueryRequestOptions>()))
                .Throws(new CosmosException("Database error", HttpStatusCode.ServiceUnavailable, 0, "activityId", 1.0));

            // Act
            var result = await _service.GetTimelineItemsAsync();

            // Assert
            result.Should().BeEmpty();
        }

        // Helper methods
        private static TimelineItem CreateTestTimelineItem(string title = "Test Item", DateTime? date = null)
        {
            return new TimelineItem
            {
                Id = Guid.NewGuid().ToString(),
                Date = date ?? DateTime.UtcNow,
                Title = title,
                Description = "Test description",
                CreatedAt = DateTime.UtcNow
            };
        }

        private static VisitorMessage CreateTestVisitorMessage()
        {
            return new VisitorMessage
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Test User",
                Email = "test@example.com",
                Message = "Test message",
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };
        }
    }
}