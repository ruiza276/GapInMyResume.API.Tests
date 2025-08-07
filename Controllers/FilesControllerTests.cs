using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Services;
using GapInMyResume.API.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace GapInMyResume.API.Tests.Controllers
{
    public class FilesControllerTests
    {
        private readonly Mock<IBlobStorageService> _mockBlobStorageService;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<ILogger<FilesController>> _mockLogger;
        private readonly FilesController _controller;

        public FilesControllerTests()
        {
            _mockBlobStorageService = new Mock<IBlobStorageService>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockLogger = new Mock<ILogger<FilesController>>();

            // Setup configuration
            _mockConfiguration.Setup(c => c["BlobStorage:ImagesContainer"]).Returns("images");
            _mockConfiguration.Setup(c => c["BlobStorage:TextFilesContainer"]).Returns("textfiles");

            _controller = new FilesController(
                _mockBlobStorageService.Object,
                _mockConfiguration.Object,
                _mockLogger.Object);
        }

        [Fact]
        public async Task UploadImage_ValidImageFile_ReturnsOkResult()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockImageFile("test.jpg", "fake image content");
            var expectedUrl = "https://storage.blob.core.windows.net/images/test.jpg";

            _mockBlobStorageService.Setup(s => s.UploadFileAsync(mockFile.Object, "images"))
                                 .ReturnsAsync(expectedUrl);

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value;

            response.Should().NotBeNull();
            response!.GetType().GetProperty("url")!.GetValue(response).Should().Be(expectedUrl);
            response.GetType().GetProperty("fileName")!.GetValue(response).Should().Be("test.jpg");
        }

        [Fact]
        public async Task UploadImage_NullFile_ReturnsBadRequest()
        {
            // Act
            var result = await _controller.UploadImage(null!);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("No file provided");
        }

        [Fact]
        public async Task UploadImage_EmptyFile_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockImageFile("test.jpg", "");
            mockFile.Setup(f => f.Length).Returns(0);

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("No file provided");
        }

        [Fact]
        public async Task UploadImage_NonImageFile_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockTextFile("test.txt", "not an image");

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Only image files are allowed");
        }

        [Fact]
        public async Task UploadImage_FileTooLarge_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockImageFile("large.jpg", "content");
            mockFile.Setup(f => f.Length).Returns(11 * 1024 * 1024); // 11MB > 10MB limit

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File size cannot exceed 10MB");
        }

        [Fact]
        public async Task UploadTextFile_ValidTextFile_ReturnsOkResult()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockTextFile("test.txt", "Hello world");
            var expectedUrl = "https://storage.blob.core.windows.net/textfiles/test.txt";

            _mockBlobStorageService.Setup(s => s.UploadFileAsync(mockFile.Object, "textfiles"))
                                 .ReturnsAsync(expectedUrl);

            // Act
            var result = await _controller.UploadTextFile(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value;

            response.Should().NotBeNull();
            response!.GetType().GetProperty("url")!.GetValue(response).Should().Be(expectedUrl);
            response.GetType().GetProperty("fileName")!.GetValue(response).Should().Be("test.txt");
        }

        [Fact]
        public async Task UploadTextFile_ImageFile_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockImageFile("test.jpg", "fake image");

            // Act
            var result = await _controller.UploadTextFile(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Only text files are allowed");
        }

        [Fact]
        public async Task UploadTextFile_FileTooLarge_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = TestHelpers.CreateMockTextFile("large.txt", "content");
            mockFile.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6MB > 5MB limit

            // Act
            var result = await _controller.UploadTextFile(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File size cannot exceed 5MB");
        }

        [Fact]
        public async Task DownloadFile_ValidContainer_ReturnsFileResult()
        {
            // Arrange
            var containerName = "images";
            var fileName = "test.jpg";
            var fileContent = "fake file content";
            var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(fileContent));

            _mockBlobStorageService.Setup(s => s.DownloadFileAsync(fileName, containerName))
                                 .ReturnsAsync(stream);

            // Act
            var result = await _controller.DownloadFile(containerName, fileName);

            // Assert
            result.Should().BeOfType<FileStreamResult>();
            var fileResult = result as FileStreamResult;
            fileResult!.FileDownloadName.Should().Be(fileName);
            fileResult.ContentType.Should().Be("image/jpeg");
        }

        [Fact]
        public async Task DownloadFile_InvalidContainer_ReturnsBadRequest()
        {
            // Arrange
            var invalidContainer = "invalid-container";
            var fileName = "test.jpg";

            // Act
            var result = await _controller.DownloadFile(invalidContainer, fileName);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Invalid container name");
        }

        [Fact]
        public async Task DownloadFile_FileNotFound_ReturnsNotFound()
        {
            // Arrange
            var containerName = "images";
            var fileName = "nonexistent.jpg";

            _mockBlobStorageService.Setup(s => s.DownloadFileAsync(fileName, containerName))
                                 .ThrowsAsync(new Exception("File not found"));

            // Act
            var result = await _controller.DownloadFile(containerName, fileName);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }
    }
}