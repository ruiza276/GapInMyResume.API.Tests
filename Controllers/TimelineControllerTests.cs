using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Models;
using GapInMyResume.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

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
        public async Task GetTimelineItemByDate_ValidDate_ReturnsItem()
        {
            // Arrange
            var targetDate = new DateTime(2024, 1, 15);
            var dateString = "2024-01-15";
            var timelineItem = CreateTestTimelineItem("Test Item", targetDate);

            var allItems = new List<TimelineItem> { timelineItem };

            object cacheValue = null;
            _mockMemoryCache.Setup(c => c.TryGetValue($"timeline_date_{dateString}", out cacheValue))
                          .Returns(false);

            _mockCosmosDbService.Setup(s => s.GetTimelineItemsAsync())
                              .ReturnsAsync(allItems);

            // Act
            var result = await _controller.GetTimelineItemByDate(dateString);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var returnedItem = okResult!.Value as TimelineItem;
            returnedItem!.Title.Should().Be("Test Item");
            returnedItem.Date.Date.Should().Be(targetDate.Date);
        }

        [Fact]
        public async Task GetTimelineItemByDate_InvalidDateFormat_ReturnsBadRequest()
        {
            // Arrange
            var invalidDate = "not-a-date";

            // Act
            var result = await _controller.GetTimelineItemByDate(invalidDate);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Invalid date format. Expected format: YYYY-MM-DD");
        }

        [Fact]
        public async Task GetTimelineItemByDate_NoItemForDate_ReturnsNotFound()
        {
            // Arrange
            var dateString = "2024-01-15";
            var emptyItems = new List<TimelineItem>();

            object cacheValue = null;
            _mockMemoryCache.Setup(c => c.TryGetValue($"timeline_date_{dateString}", out cacheValue))
                          .Returns(false);

            _mockCosmosDbService.Setup(s => s.GetTimelineItemsAsync())
                              .ReturnsAsync(emptyItems);

            // Act
            var result = await _controller.GetTimelineItemByDate(dateString);

            // Assert
            result.Result.Should().BeOfType<NotFoundObjectResult>();
            var notFoundResult = result.Result as NotFoundObjectResult;
            notFoundResult!.Value.Should().Be("No timeline item found for date: 2024-01-15");
        }

        [Fact]
        public async Task CreateTimelineItem_WithImageFile_ReturnsCreatedResult()
        {
            // Arrange
            var dto = CreateTestTimelineItemDto();
            var mockFile = CreateMockImageFile("test.jpg", "fake image content");
            dto.File = mockFile.Object;

            var fileUrl = "https://storage.blob.core.windows.net/images/test.jpg";
            var createdItem = CreateTestTimelineItem();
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
            _mockMemoryCache.Verify(c => c.Remove("timeline_items"), Times.Once);
        }

        [Fact]
        public async Task CreateTimelineItem_WithTextFile_UploadsToTextContainer()
        {
            // Arrange
            var dto = CreateTestTimelineItemDto();
            var mockFile = CreateMockTextFile("test.txt", "text content");
            dto.File = mockFile.Object;

            var fileUrl = "https://storage.blob.core.windows.net/textfiles/test.txt";
            var createdItem = CreateTestTimelineItem();
            createdItem.FileUrl = fileUrl;
            createdItem.FileType = "text";

            _mockBlobStorageService.Setup(s => s.UploadFileAsync(dto.File, "textfiles"))
                                 .ReturnsAsync(fileUrl);

            _mockCosmosDbService.Setup(s => s.CreateTimelineItemAsync(It.IsAny<TimelineItem>()))
                              .ReturnsAsync(createdItem);

            // Act
            var result = await _controller.CreateTimelineItem(dto);

            // Assert
            result.Result.Should().BeOfType<CreatedAtActionResult>();
            _mockBlobStorageService.Verify(s => s.UploadFileAsync(dto.File, "textfiles"), Times.Once);
        }

        [Fact]
        public async Task CreateTimelineItem_FileTooLarge_ReturnsBadRequest()
        {
            // Arrange
            var dto = CreateTestTimelineItemDto();
            var mockFile = CreateMockImageFile("large.jpg", "content");
            mockFile.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6MB > 5MB limit
            dto.File = mockFile.Object;

            // Act
            var result = await _controller.CreateTimelineItem(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File size must be less than 5MB");
        }

        [Fact]
        public async Task CreateTimelineItem_UnsupportedFileType_ReturnsBadRequest()
        {
            // Arrange
            var dto = CreateTestTimelineItemDto();
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.ContentType).Returns("application/exe");
            mockFile.Setup(f => f.Length).Returns(1000);
            dto.File = mockFile.Object;

            // Act
            var result = await _controller.CreateTimelineItem(dto);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File type not supported");
        }

        [Fact]
        public async Task UpdateTimelineItem_ExistingItemWithNewFile_UpdatesSuccessfully()
        {
            // Arrange
            var itemId = "existing-id";
            var dto = CreateTestTimelineItemDto();
            var mockFile = CreateMockImageFile("new.jpg", "new content");
            dto.File = mockFile.Object;

            var existingItem = CreateTestTimelineItem();
            var updatedItem = CreateTestTimelineItem();
            var newFileUrl = "https://storage.blob.core.windows.net/images/new.jpg";

            _mockCosmosDbService.Setup(s => s.GetTimelineItemAsync(itemId))
                              .ReturnsAsync(existingItem);

            _mockBlobStorageService.Setup(s => s.UploadFileAsync(dto.File, "images"))
                                 .ReturnsAsync(newFileUrl);

            _mockCosmosDbService.Setup(s => s.UpdateTimelineItemAsync(itemId, It.IsAny<TimelineItem>()))
                              .ReturnsAsync(updatedItem);

            // Act
            var result = await _controller.UpdateTimelineItem(itemId, dto);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            _mockMemoryCache.Verify(c => c.Remove("timeline_items"), Times.Once);
        }

        // Helper methods
        private static TimelineItem CreateTestTimelineItem(
            string title = "Test Timeline Item",
            DateTime? date = null)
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

        private static CreateTimelineItemDto CreateTestTimelineItemDto(
            string title = "Test Timeline Item",
            string description = "Test description")
        {
            return new CreateTimelineItemDto
            {
                Date = DateTime.UtcNow,
                Title = title,
                Description = description
            };
        }

        private static Mock<IFormFile> CreateMockImageFile(string fileName = "test.jpg", string content = "fake image content")
        {
            var mockFile = new Mock<IFormFile>();
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);

            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(bytes.Length);
            mockFile.Setup(f => f.ContentType).Returns("image/jpeg");
            mockFile.Setup(f => f.OpenReadStream()).Returns(stream);

            return mockFile;
        }

        private static Mock<IFormFile> CreateMockTextFile(string fileName = "test.txt", string content = "fake text content")
        {
            var mockFile = new Mock<IFormFile>();
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);

            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(bytes.Length);
            mockFile.Setup(f => f.ContentType).Returns("text/plain");
            mockFile.Setup(f => f.OpenReadStream()).Returns(stream);

            return mockFile;
        }
    }
}
