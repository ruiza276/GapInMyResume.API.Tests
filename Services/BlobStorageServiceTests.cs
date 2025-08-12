using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using FluentAssertions;
using GapInMyResume.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

namespace GapInMyResume.API.Tests.Services
{
    public class BlobStorageServiceTests
    {
        private readonly Mock<BlobServiceClient> _mockBlobServiceClient;
        private readonly Mock<BlobContainerClient> _mockContainerClient;
        private readonly Mock<BlobClient> _mockBlobClient;
        private readonly Mock<ILogger<BlobStorageService>> _mockLogger;
        private readonly BlobStorageService _service;

        public BlobStorageServiceTests()
        {
            _mockBlobServiceClient = new Mock<BlobServiceClient>();
            _mockContainerClient = new Mock<BlobContainerClient>();
            _mockBlobClient = new Mock<BlobClient>();
            _mockLogger = new Mock<ILogger<BlobStorageService>>();

            _mockBlobServiceClient.Setup(c => c.GetBlobContainerClient(It.IsAny<string>()))
                                 .Returns(_mockContainerClient.Object);

            _mockContainerClient.Setup(c => c.GetBlobClient(It.IsAny<string>()))
                               .Returns(_mockBlobClient.Object);

            _service = new BlobStorageService(_mockBlobServiceClient.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task UploadFileAsync_ValidFile_ReturnsFileUrl()
        {
            // Arrange
            var mockFile = CreateMockFile("test.jpg", "fake content", "image/jpeg");
            var containerName = "images";
            var expectedUrl = "https://storage.blob.core.windows.net/images/test.jpg";

            _mockBlobClient.Setup(b => b.Uri).Returns(new Uri(expectedUrl));

            var mockCreateResponse = new Mock<Azure.Response<BlobContainerInfo>>();
            _mockContainerClient.Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), null, null, default))
                               .ReturnsAsync(mockCreateResponse.Object);

            var mockUploadResponse = new Mock<Azure.Response<BlobContentInfo>>();
            _mockBlobClient.Setup(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), default))
                          .ReturnsAsync(mockUploadResponse.Object);

            // Act
            var result = await _service.UploadFileAsync(mockFile.Object, containerName);

            // Assert
            result.Should().Be(expectedUrl);
            _mockBlobClient.Verify(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), default), Times.Once);
        }

        [Fact]
        public async Task DeleteFileAsync_ExistingFile_ReturnsTrue()
        {
            // Arrange
            var fileName = "test.jpg";
            var containerName = "images";

            var mockDeleteResponse = new Mock<Azure.Response<bool>>();
            mockDeleteResponse.Setup(r => r.Value).Returns(true);

            _mockBlobClient.Setup(b => b.DeleteIfExistsAsync(DeleteSnapshotsOption.None, null, default))
                          .ReturnsAsync(mockDeleteResponse.Object);

            // Act
            var result = await _service.DeleteFileAsync(fileName, containerName);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task DeleteFileAsync_NonExistentFile_ReturnsFalse()
        {
            // Arrange
            var fileName = "nonexistent.jpg";
            var containerName = "images";

            var mockDeleteResponse = new Mock<Azure.Response<bool>>();
            mockDeleteResponse.Setup(r => r.Value).Returns(false);

            _mockBlobClient.Setup(b => b.DeleteIfExistsAsync(DeleteSnapshotsOption.None, null, default))
                          .ReturnsAsync(mockDeleteResponse.Object);

            // Act
            var result = await _service.DeleteFileAsync(fileName, containerName);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task DownloadFileAsync_ExistingFile_ReturnsStream()
        {
            // Arrange
            var fileName = "test.jpg";
            var containerName = "images";
            var fileContent = "fake file content";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));

            var mockDownloadResponse = new Mock<Azure.Response<BlobDownloadStreamingResult>>();
            var mockDownloadResult = new Mock<BlobDownloadStreamingResult>();
            mockDownloadResult.Setup(r => r.Content).Returns(stream);
            mockDownloadResponse.Setup(r => r.Value).Returns(mockDownloadResult.Object);

            _mockBlobClient.Setup(b => b.DownloadStreamingAsync(
                It.IsAny<BlobDownloadOptions>(),
                It.IsAny<CancellationToken>()));

            // Act
            var result = await _service.DownloadFileAsync(fileName, containerName);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeSameAs(stream);
        }

        [Fact]
        public async Task UploadFileAsync_ThrowsException_LogsErrorAndRethrows()
        {
            // Arrange
            var mockFile = CreateMockFile("test.jpg", "content", "image/jpeg");
            var containerName = "images";

            _mockContainerClient.Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), null, null, default))
                               .ThrowsAsync(new Exception("Storage error"));

            // Act & Assert
            await _service.Invoking(s => s.UploadFileAsync(mockFile.Object, containerName))
                         .Should().ThrowAsync<Exception>()
                         .WithMessage("Storage error");
        }

        private static Mock<IFormFile> CreateMockFile(string fileName, string content, string contentType)
        {
            var mockFile = new Mock<IFormFile>();
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);

            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(bytes.Length);
            mockFile.Setup(f => f.ContentType).Returns(contentType);
            mockFile.Setup(f => f.OpenReadStream()).Returns(stream);

            return mockFile;
        }
    }
}
