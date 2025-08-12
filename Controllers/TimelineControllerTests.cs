using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
using GapInMyResume.API.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace GapInMyResume.API.Tests.Controllers
{
    public class TimelineControllerTests
    {
        private readonly Mock<ICosmosDbService> _mockCosmosDbService;
        private readonly Mock<IBlobStorageService> _mockBlobStorageService;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMemoryCache> _mockMemoryCache;
        private readonly Mock<ILogger<TimelineController>> _mockLogger;
        private readonly TimelineController _controller;

        public TimelineControllerTests()
        {
            _mockCosmosDbService = new Mock<ICosmosDbService>();
            _mockBlobStorageService = new Mock<IBlobStorageService>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMemoryCache = new Mock<IMemoryCache>();
            _mockLogger = new Mock<ILogger<TimelineController>>();

            // Setup configuration
            _mockConfiguration.Setup(c => c["BlobStorage:ImagesContainer"]).Returns("images");
            _mockConfiguration.Setup(c => c["BlobStorage:TextFilesContainer"]).Returns("textfiles");

            _controller = new TimelineController(
                _mockCosmosDbService.Object,
                _mockBlobStorageService.Object,
                _mockConfiguration.Object,
                _mockMemoryCache.Object,
                _mockLogger.Object);
        }

        [Fact]
        public async Task GetTimelineItems_ReturnsOkResultWithItems()
        {
            // Arrange
            var items = new List<TimelineItem>
            {
                TestHelpers.CreateTestTimelineItem("Item 1"),
                TestHelpers.CreateTestTimelineItem("Item 2")
            };

            _mockCosmosDbService.Setup(s => s.GetTimelineItemsAsync())
                              .ReturnsAsync(items);

            // Act
            var result = await _controller.GetTimelineItems();

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedItems = okResult!.Value as IEnumerable<TimelineItem>;
            returnedItems.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetTimelineItem_ExistingId_ReturnsOkResult()
        {
            // Arrange
            var item = TestHelpers.CreateTestTimelineItem();
            _mockCosmosDbService.Setup(s => s.GetTimelineItemAsync(item.Id))
                              .ReturnsAsync(item);

            // Act
            var result = await _controller.GetTimelineItem(item.Id);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedItem = okResult!.Value as TimelineItem;
            returnedItem!.Id.Should().Be(item.Id);
        }

        [Fact]
        public async Task GetTimelineItem_NonExistentId_ReturnsNotFound()
        {
            // Arrange
            var nonExistentId = "non-existent-id";
            _mockCosmosDbService.Setup(s => s.GetTimelineItemAsync(nonExistentId))
                              .ReturnsAsync((TimelineItem?)null);

            // Act
            var result = await _controller.GetTimelineItem(nonExistentId);

            // Assert
            result.Result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task CreateTimelineItem_ValidDtoWithoutFile_ReturnsCreatedResult()
        {
            // Arrange
            var dto = TestHelpers.CreateTestTimelineItemDto();
            var createdItem = TestHelpers.CreateTestTimelineItem();

            _mockCosmosDbService.Setup(s => s.CreateTimelineItemAsync(It.IsAny<TimelineItem>()))
                              .ReturnsAsync(createdItem);

            // Act
            var result = await _controller.CreateTimelineItem(dto);

            // Assert
            result.Result.Should().BeOfType<CreatedAtActionResult>();
            var createdResult = result.Result as CreatedAtActionResult;
            var returnedItem = createdResult!.Value as TimelineItem;
            returnedItem!.Title.Should().Be(dto.Title);
            returnedItem.Description.Should().Be(dto.Description);
        }

        [Fact]
        public async Task CreateTimelineItem_ValidDtoWithImageFile_ReturnsCreatedResult()
        {
            // Arrange
            var dto = TestHelpers.CreateTestTimelineItemDto();
            var mockFile = TestHelpers.CreateMockImageFile();
            dto.File = mockFile.Object;

            var fileUrl = "https://storage.blob.core.windows.net/images/test.jpg";
            var createdItem = TestHelpers.CreateTestTimelineItem();
            createdItem.FileUrl = fileUrl;
            createdItem.FileType = "image";

            _mockBlobStorageService.Setup(s => s.UploadFileAsync(dto.File, "images"))
                                 .ReturnsAsync(fileUrl);

            _mockCosmosDbService.Setup(s => s.CreateTimelineItemAsync(It.IsAny<TimelineItem>()))
                              .ReturnsAsync(createdItem);

            // Act
            var result = await _controller.CreateTimelineItem(dto);

            // Assert
            result.Result.Should().BeOfType<CreatedAtActionResult>();
            var createdResult = result.Result as CreatedAtActionResult;
            var returnedItem = createdResult!.Value as TimelineItem;
            returnedItem!.FileUrl.Should().Be(fileUrl);
            returnedItem.FileType.Should().Be("image");
        }

        [Fact]
        public async Task UpdateTimelineItem_ExistingId_ReturnsOkResult()
        {
            // Arrange
            var itemId = "existing-id";
            var dto = TestHelpers.CreateTestTimelineItemDto();
            var existingItem = TestHelpers.CreateTestTimelineItem();
            var updatedItem = TestHelpers.CreateTestTimelineItem();

            _mockCosmosDbService.Setup(s => s.GetTimelineItemAsync(itemId))
                              .ReturnsAsync(existingItem);

            _mockCosmosDbService.Setup(s => s.UpdateTimelineItemAsync(itemId, It.IsAny<TimelineItem>()))
                              .ReturnsAsync(updatedItem);

            // Act
            var result = await _controller.UpdateTimelineItem(itemId, dto);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task UpdateTimelineItem_NonExistentId_ReturnsNotFound()
        {
            // Arrange
            var nonExistentId = "non-existent-id";
            var dto = TestHelpers.CreateTestTimelineItemDto();

            _mockCosmosDbService.Setup(s => s.GetTimelineItemAsync(nonExistentId))
                              .ReturnsAsync((TimelineItem?)null);

            // Act
            var result = await _controller.UpdateTimelineItem(nonExistentId, dto);

            // Assert
            result.Result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task DeleteTimelineItem_ExistingId_ReturnsNoContent()
        {
            // Arrange
            var itemId = "existing-id";
            _mockCosmosDbService.Setup(s => s.DeleteTimelineItemAsync(itemId))
                              .ReturnsAsync(true);

            // Act
            var result = await _controller.DeleteTimelineItem(itemId);

            // Assert
            result.Should().BeOfType<NoContentResult>();
        }

        [Fact]
        public async Task DeleteTimelineItem_NonExistentId_ReturnsNotFound()
        {
            // Arrange
            var itemId = "non-existent-id";
            _mockCosmosDbService.Setup(s => s.DeleteTimelineItemAsync(itemId))
                              .ReturnsAsync(false);

            // Act
            var result = await _controller.DeleteTimelineItem(itemId);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }
    }
}