using GapInMyResume.API.Models;
using Microsoft.AspNetCore.Http;
using Moq;
using System.Text;

namespace GapInMyResume.API.Tests.Helpers
{
    public static class TestHelpers
    {
        public static VisitorMessage CreateTestVisitorMessage(
            string name = "Test User",
            string email = "test@example.com",
            string message = "Test message")
        {
            return new VisitorMessage
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Email = email,
                Message = message,
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };
        }

        public static CreateVisitorMessageDto CreateTestVisitorMessageDto(
            string name = "Test User",
            string email = "test@example.com",
            string message = "Test message")
        {
            return new CreateVisitorMessageDto
            {
                Name = name,
                Email = email,
                Message = message
            };
        }

        public static TimelineItem CreateTestTimelineItem(
            string title = "Test Timeline Item",
            string description = "Test description")
        {
            return new TimelineItem
            {
                Id = Guid.NewGuid().ToString(),
                Date = DateTime.UtcNow,
                Title = title,
                Description = description,
                CreatedAt = DateTime.UtcNow
            };
        }

        public static CreateTimelineItemDto CreateTestTimelineItemDto(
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

        public static Mock<IFormFile> CreateMockImageFile(
            string fileName = "test.jpg",
            string content = "fake image content")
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

        public static Mock<IFormFile> CreateMockTextFile(
            string fileName = "test.txt",
            string content = "fake text content")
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