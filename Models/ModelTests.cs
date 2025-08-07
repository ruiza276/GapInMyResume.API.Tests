using FluentAssertions;
using GapInMyResume.API.Models;
using System.ComponentModel.DataAnnotations;
using System;
namespace GapInMyResume.API.Tests.Models
{
    public class ModelTests
    {
        [Fact]
        public void VisitorMessage_DefaultValues_AreSetCorrectly()
        {
            // Act
            var message = new VisitorMessage();

            // Assert
            message.Id.Should().NotBeNullOrEmpty();
            message.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
            message.IsRead.Should().BeFalse();
        }

        [Fact]
        public void VisitorMessage_WithValidData_PassesValidation()
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = "Test User",
                Email = "test@example.com",
                Message = "This is a test message"
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Fact]
        public void VisitorMessage_WithInvalidEmail_FailsValidation()
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = "Test User",
                Email = "invalid-email",
                Message = "This is a test message"
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.ErrorMessage.Should().Contain("Email");
        }

        [Fact]
        public void VisitorMessage_WithEmptyRequiredFields_FailsValidation()
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = "",
                Email = "",
                Message = ""
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().HaveCount(3);
            validationResults.Should().Contain(vr => vr.MemberNames.Contains(nameof(VisitorMessage.Name)));
            validationResults.Should().Contain(vr => vr.MemberNames.Contains(nameof(VisitorMessage.Email)));
            validationResults.Should().Contain(vr => vr.MemberNames.Contains(nameof(VisitorMessage.Message)));
        }

        [Fact]
        public void TimelineItem_DefaultValues_AreSetCorrectly()
        {
            // Act
            var item = new TimelineItem();

            // Assert
            item.Id.Should().NotBeNullOrEmpty();
            item.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
            item.Title.Should().BeEmpty();
            item.Description.Should().BeEmpty();
            item.FileType.Should().BeEmpty();
        }

        [Fact]
        public void TimelineItem_WithValidData_PassesValidation()
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = DateTime.UtcNow,
                Title = "Test Timeline Item",
                Description = "This is a test description"
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Fact]
        public void CreateVisitorMessageDto_WithValidData_PassesValidation()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "test@example.com",
                Message = "This is a test message"
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Fact]
        public void CreateTimelineItemDto_WithValidData_PassesValidation()
        {
            // Arrange
            var dto = new CreateTimelineItemDto
            {
                Date = DateTime.UtcNow,
                Title = "Test Timeline Item",
                Description = "This is a test description"
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void CreateVisitorMessageDto_WithInvalidName_FailsValidation(string invalidName)
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = invalidName,
                Email = "test@example.com",
                Message = "This is a test message"
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(CreateVisitorMessageDto.Name));
        }

        [Theory]
        [InlineData("")]
        [InlineData("invalid-email")]
        [InlineData("test@")]
        [InlineData("@example.com")]
        public void CreateVisitorMessageDto_WithInvalidEmail_FailsValidation(string invalidEmail)
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = invalidEmail,
                Message = "This is a test message"
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().NotBeEmpty();
            validationResults.Should().Contain(vr => vr.MemberNames.Contains(nameof(CreateVisitorMessageDto.Email)));
        }

        private static IList<ValidationResult> ValidateModel(object model)
        {
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(model);
            Validator.TryValidateObject(model, validationContext, validationResults, true);
            return validationResults;
        }
    }
}