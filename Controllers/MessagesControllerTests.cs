using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;

namespace GapInMyResume.API.Tests.Controllers
{
    public class MessagesControllerTests
    {
        private readonly Mock<ICosmosDbService> _mockCosmosDbService;
        private readonly Mock<IMemoryCache> _mockMemoryCache;
        private readonly Mock<ILogger<MessagesController>> _mockLogger;
        private readonly MessagesController _controller;

        public MessagesControllerTests()
        {
            _mockCosmosDbService = new Mock<ICosmosDbService>();
            _mockMemoryCache = new Mock<IMemoryCache>();
            _mockLogger = new Mock<ILogger<MessagesController>>();
            _controller = new MessagesController(_mockCosmosDbService.Object, _mockMemoryCache.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task GetMessages_CacheHit_ReturnsCachedMessages()
        {
            // Arrange
            var cachedMessages = new List<VisitorMessage>
            {
                CreateTestVisitorMessage("Cached User", "cached@test.com")
            };

            object cacheValue = cachedMessages;
            _mockMemoryCache.Setup(c => c.TryGetValue("messages_all", out cacheValue))
                          .Returns(true);

            // Act
            var result = await _controller.GetMessages();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedMessages = okResult!.Value as IEnumerable<VisitorMessage>;
            returnedMessages.Should().HaveCount(1);
            _mockCosmosDbService.Verify(s => s.GetMessagesAsync(), Times.Never);
        }

        [Fact]
        public async Task GetMessages_CacheMiss_FetchesFromDatabase()
        {
            // Arrange
            var messages = new List<VisitorMessage>
            {
                CreateTestVisitorMessage("User 1", "user1@test.com"),
                CreateTestVisitorMessage("User 2", "user2@test.com")
            };

            object cacheValue = null;
            _mockMemoryCache.Setup(c => c.TryGetValue("messages_all", out cacheValue))
                          .Returns(false);

            _mockCosmosDbService.Setup(s => s.GetMessagesAsync())
                              .ReturnsAsync(messages);

            // Act
            var result = await _controller.GetMessages();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedMessages = okResult!.Value as IEnumerable<VisitorMessage>;
            returnedMessages.Should().HaveCount(2);
            _mockMemoryCache.Verify(c => c.Set("messages_all", messages, It.IsAny<TimeSpan>()), Times.Once);
        }

        [Fact]
        public async Task CreateMessage_ValidDto_ReturnsCreatedResult()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "Test@Example.COM", // Mixed case to test lowercasing
                Message = "Test message"
            };
            var createdMessage = CreateTestVisitorMessage();

            _mockCosmosDbService.Setup(s => s.CreateMessageAsync(It.IsAny<VisitorMessage>()))
                              .ReturnsAsync(createdMessage);

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<CreatedAtActionResult>();
            var createdResult = result.Result as CreatedAtActionResult;
            var returnedMessage = createdResult!.Value as VisitorMessage;
            returnedMessage!.Name.Should().Be("Test User");
            returnedMessage.Email.Should().Be("test@example.com"); // Should be lowercased
            _mockMemoryCache.Verify(c => c.Remove("messages_all"), Times.Once);
        }

        [Fact]
        public async Task CreateMessage_NameTooLong_ReturnsBadRequest()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = new string('a', 101), // 101 characters > 100 limit
                Email = "test@example.com",
                Message = "Test message"
            };

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Name is required and must be less than 100 characters");
        }

        [Fact]
        public async Task CreateMessage_InvalidEmail_ReturnsBadRequest()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "invalid-email",
                Message = "Test message"
            };

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Please provide a valid email address");
        }

        [Fact]
        public async Task CreateMessage_MessageTooLong_ReturnsBadRequest()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "test@example.com",
                Message = new string('a', 2001) // 2001 characters > 2000 limit
            };

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Message is required and must be less than 2000 characters");
        }

        [Fact]
        public async Task DeleteMessage_ExistingId_ReturnsNoContent()
        {
            // Arrange
            var messageId = "existing-id";
            _mockCosmosDbService.Setup(s => s.DeleteMessageAsync(messageId))
                              .ReturnsAsync(true);

            // Act
            var result = await _controller.DeleteMessage(messageId);

            // Assert
            result.Should().BeOfType<NoContentResult>();
            _mockMemoryCache.Verify(c => c.Remove("messages_all"), Times.Once);
        }

        [Fact]
        public async Task MarkAsRead_ValidId_ReturnsOkResult()
        {
            // Arrange
            var messageId = "valid-id";

            // Act
            var result = await _controller.MarkAsRead(messageId);

            // Assert
            result.Should().BeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value;
            response!.GetType().GetProperty("id")!.GetValue(response).Should().Be(messageId);
            _mockMemoryCache.Verify(c => c.Remove("messages_all"), Times.Once);
        }

        [Fact]
        public async Task GetMessageStats_ReturnsStatsWithCorrectCounts()
        {
            // Arrange
            var messages = new List<VisitorMessage>
            {
                CreateTestVisitorMessage("User 1", "user1@test.com", isRead: false, daysAgo: 1),
                CreateTestVisitorMessage("User 2", "user2@test.com", isRead: true, daysAgo: 3),
                CreateTestVisitorMessage("User 3", "user3@test.com", isRead: false, daysAgo: 10),
                CreateTestVisitorMessage("User 4", "user4@test.com", isRead: true, daysAgo: 35)
            };

            object cacheValue = null;
            _mockMemoryCache.Setup(c => c.TryGetValue("message_stats", out cacheValue))
                          .Returns(false);

            _mockCosmosDbService.Setup(s => s.GetMessagesAsync())
                              .ReturnsAsync(messages);

            // Act
            var result = await _controller.GetMessageStats();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var stats = okResult!.Value;

            stats!.GetType().GetProperty("TotalMessages")!.GetValue(stats).Should().Be(4);
            stats.GetType().GetProperty("UnreadMessages")!.GetValue(stats).Should().Be(2);
            stats.GetType().GetProperty("MessagesThisWeek")!.GetValue(stats).Should().Be(2);
            stats.GetType().GetProperty("MessagesThisMonth")!.GetValue(stats).Should().Be(3);
        }

        // Helper method
        private static VisitorMessage CreateTestVisitorMessage(
            string name = "Test User",
            string email = "test@example.com",
            bool isRead = false,
            int daysAgo = 0)
        {
            return new VisitorMessage
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Email = email,
                Message = "Test message",
                Timestamp = DateTime.UtcNow.AddDays(-daysAgo),
                IsRead = isRead
            };
        }
    }
}
