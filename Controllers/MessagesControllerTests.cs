using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
using GapInMyResume.API.Tests.Helpers;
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
        public async Task GetMessages_ReturnsOkResultWithMessages()
        {
            // Arrange
            var messages = new List<VisitorMessage>
            {
                TestHelpers.CreateTestVisitorMessage("User 1", "user1@test.com"),
                TestHelpers.CreateTestVisitorMessage("User 2", "user2@test.com")
            };

            _mockCosmosDbService.Setup(s => s.GetMessagesAsync())
                              .ReturnsAsync(messages);

            // Act
            var result = await _controller.GetMessages();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedMessages = okResult!.Value as IEnumerable<VisitorMessage>;
            returnedMessages.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetMessages_ServiceThrowsException_Returns500()
        {
            // Arrange
            _mockCosmosDbService.Setup(s => s.GetMessagesAsync())
                              .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetMessages();

            // Assert
            result.Result.Should().BeOfType<ObjectResult>();
            var objectResult = result.Result as ObjectResult;
            objectResult!.StatusCode.Should().Be(500);
        }

        [Fact]
        public async Task CreateMessage_ValidDto_ReturnsCreatedResult()
        {
            // Arrange
            var dto = TestHelpers.CreateTestVisitorMessageDto();
            var createdMessage = TestHelpers.CreateTestVisitorMessage();

            _mockCosmosDbService.Setup(s => s.CreateMessageAsync(It.IsAny<VisitorMessage>()))
                              .ReturnsAsync(createdMessage);

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<CreatedAtActionResult>();
            var createdResult = result.Result as CreatedAtActionResult;
            var returnedMessage = createdResult!.Value as VisitorMessage;
            returnedMessage!.Name.Should().Be(dto.Name);
            returnedMessage.Email.Should().Be(dto.Email.ToLowerInvariant());
        }

        [Fact]
        public async Task CreateMessage_InvalidModelState_ReturnsBadRequest()
        {
            // Arrange
            var dto = TestHelpers.CreateTestVisitorMessageDto();
            _controller.ModelState.AddModelError("Email", "Invalid email format");

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task CreateMessage_ServiceThrowsException_Returns500()
        {
            // Arrange
            var dto = TestHelpers.CreateTestVisitorMessageDto();
            _mockCosmosDbService.Setup(s => s.CreateMessageAsync(It.IsAny<VisitorMessage>()))
                              .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.CreateMessage(dto);

            // Assert
            result.Result.Should().BeOfType<ObjectResult>();
            var objectResult = result.Result as ObjectResult;
            objectResult!.StatusCode.Should().Be(500);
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
        }

        [Fact]
        public async Task DeleteMessage_NonExistentId_ReturnsNotFound()
        {
            // Arrange
            var messageId = "non-existent-id";
            _mockCosmosDbService.Setup(s => s.DeleteMessageAsync(messageId))
                              .ReturnsAsync(false);

            // Act
            var result = await _controller.DeleteMessage(messageId);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }
    }
}