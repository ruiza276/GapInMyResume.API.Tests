using GapInMyResume.API.Models;
using Microsoft.AspNetCore.Http;
using Moq;
using System.Text;

namespace GapInMyResume.API.Tests.TestUtilities
{
    public static class TestDataBuilder
    {
        public static VisitorMessage BuildVisitorMessage(Action<VisitorMessage>? configure = null)
        {
            var message = new VisitorMessage
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Test User",
                Email = "test@example.com",
                Message = "Test message content",
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };

            configure?.Invoke(message);
            return message;
        }

        public static CreateVisitorMessageDto BuildCreateVisitorMessageDto(Action<CreateVisitorMessageDto>? configure = null)
        {
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "test@example.com",
                Message = "Test message content"
            };

            configure?.Invoke(dto);
            return dto;
        }

        public static TimelineItem BuildTimelineItem(Action<TimelineItem>? configure = null)
        {
            var item = new TimelineItem
            {
                Id = Guid.NewGuid().ToString(),
                Date = DateTime.UtcNow,
                Title = "Test Timeline Item",
                Description = "Test description content",
                CreatedAt = DateTime.UtcNow,
                FileType = string.Empty
            };

            configure?.Invoke(item);
            return item;
        }

        public static CreateTimelineItemDto BuildCreateTimelineItemDto(Action<CreateTimelineItemDto>? configure = null)
        {
            var dto = new CreateTimelineItemDto
            {
                Date = DateTime.UtcNow,
                Title = "Test Timeline Item",
                Description = "Test description content"
            };

            configure?.Invoke(dto);
            return dto;
        }

        public static Mock<IFormFile> BuildMockFile(
            string fileName = "test.txt",
            string content = "test content",
            string contentType = "text/plain",
            Action<Mock<IFormFile>>? configure = null)
        {
            var mockFile = new Mock<IFormFile>();
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);

            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(bytes.Length);
            mockFile.Setup(f => f.ContentType).Returns(contentType);
            mockFile.Setup(f => f.OpenReadStream()).Returns(stream);

            configure?.Invoke(mockFile);
            return mockFile;
        }

        public static Mock<IFormFile> BuildMockImageFile(
            string fileName = "test.jpg",
            string content = "fake image content")
        {
            return BuildMockFile(fileName, content, "image/jpeg");
        }

        public static Mock<IFormFile> BuildMockTextFile(
            string fileName = "test.txt",
            string content = "fake text content")
        {
            return BuildMockFile(fileName, content, "text/plain");
        }

        public static IEnumerable<VisitorMessage> BuildVisitorMessageCollection(int count = 3)
        {
            return Enumerable.Range(1, count)
                .Select(i => BuildVisitorMessage(msg =>
                {
                    msg.Name = $"User {i}";
                    msg.Email = $"user{i}@example.com";
                    msg.Message = $"Message content {i}";
                    msg.Timestamp = DateTime.UtcNow.AddDays(-i);
                }));
        }

        public static IEnumerable<TimelineItem> BuildTimelineItemCollection(int count = 3)
        {
            return Enumerable.Range(1, count)
                .Select(i => BuildTimelineItem(item =>
                {
                    item.Title = $"Timeline Item {i}";
                    item.Description = $"Description for item {i}";
                    item.Date = DateTime.UtcNow.AddDays(-i);
                }));
        }
    }
}