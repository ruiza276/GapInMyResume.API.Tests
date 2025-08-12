using FluentAssertions;
using GapInMyResume.API.Controllers;
using GapInMyResume.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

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
            var mockFile = CreateMockImageFile("test.jpg", "fake image content");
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
            response.GetType().GetProperty("size")!.GetValue(response).Should().Be(18L);
            response.GetType().GetProperty("contentType")!.GetValue(response).Should().Be("image/jpeg");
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
            var mockFile = CreateMockImageFile("test.jpg", "");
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
            var mockFile = CreateMockTextFile("test.txt", "not an image");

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
            var mockFile = CreateMockImageFile("large.jpg", "content");
            mockFile.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6MB > 5MB limit

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File size cannot exceed 5MB to optimize storage usage");
        }

        [Fact]
        public async Task UploadImage_VerySmallFile_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = CreateMockImageFile("tiny.jpg", "x");
            mockFile.Setup(f => f.Length).Returns(50); // Less than 100 bytes

            // Act
            var result = await _controller.UploadImage(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File appears to be empty or corrupted");
        }

        [Fact]
        public async Task UploadTextFile_ValidTextFile_ReturnsOkResult()
        {
            // Arrange
            var mockFile = CreateMockTextFile("test.txt", "Hello world");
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
        public async Task UploadTextFile_FileTooLarge_ReturnsBadRequest()
        {
            // Arrange
            var mockFile = CreateMockTextFile("large.txt", "content");
            mockFile.Setup(f => f.Length).Returns(3 * 1024 * 1024); // 3MB > 2MB limit

            // Act
            var result = await _controller.UploadTextFile(mockFile.Object);

            // Assert
            result.Result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result.Result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("File size cannot exceed 2MB for text files");
        }

        [Fact]
        public async Task DownloadFile_ValidContainer_ReturnsFileResult()
        {
            // Arrange
            var containerName = "images";
            var fileName = "test.jpg";
            var fileContent = "fake file content";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));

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
        public async Task DownloadFile_InvalidFileName_ReturnsBadRequest()
        {
            // Arrange
            var containerName = "images";
            var maliciousFileName = "../../../etc/passwd";

            // Act
            var result = await _controller.DownloadFile(containerName, maliciousFileName);

            // Assert
            result.Should().BeOfType<BadRequestObjectResult>();
            var badRequestResult = result as BadRequestObjectResult;
            badRequestResult!.Value.Should().Be("Invalid filename");
        }

        [Fact]
        public async Task GetContainerInfo_ValidContainer_ReturnsInfo()
        {
            // Arrange
            var containerName = "images";

            // Act
            var result = await _controller.GetContainerInfo(containerName);

            // Assert
            result.Result.Should().BeOfType<OkObjectResult>();
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value;

            response.Should().NotBeNull();
            response!.GetType().GetProperty("containerName")!.GetValue(response).Should().Be(containerName);
            response.GetType().GetProperty("maxFileSize")!.GetValue(response).Should().Be("5MB");
        }

        // Helper methods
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