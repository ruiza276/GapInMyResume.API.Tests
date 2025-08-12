using FluentAssertions;
using GapInMyResume.API.Models;
using System.ComponentModel.DataAnnotations;

namespace GapInMyResume.API.Tests.Models
{
    public class ModelValidationTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void VisitorMessage_InvalidName_FailsValidation(string invalidName)
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = invalidName,
                Email = "test@example.com",
                Message = "Valid message"
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(VisitorMessage.Name));
        }

        [Theory]
        [InlineData("test@example.com")]
        [InlineData("user.name@domain.co.uk")]
        [InlineData("test+label@example.org")]
        public void VisitorMessage_ValidEmails_PassValidation(string validEmail)
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = "Test User",
                Email = validEmail,
                Message = "Test message"
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Theory]
        [InlineData("invalid")]
        [InlineData("@example.com")]
        [InlineData("test@")]
        [InlineData("test..test@example.com")]
        public void VisitorMessage_InvalidEmails_FailValidation(string invalidEmail)
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = "Test User",
                Email = invalidEmail,
                Message = "Test message"
            };

            // Act
            var validationResults = ValidateModel(message);

            // Assert
            validationResults.Should().NotBeEmpty();
        }

        [Fact]
        public void VisitorMessage_ExceedsStringLengthLimits_FailsValidation()
        {
            // Arrange
            var message = new VisitorMessage
            {
                Name = new string('a', 101), // Exceeds 100 char limit
                Email = new string('a', 200) + "@example.com", // Exceeds 255 char limit
                Message = new string('a', 2001) // Exceeds 2000 char limit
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
        public void TimelineItem_DefaultDate_FailsValidation()
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = default(DateTime), // Invalid date
                Title = "Valid Title",
                Description = "Valid Description"
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(TimelineItem.Date));
        }

        [Fact]
        public void TimelineItem_ExceedsTitleLength_FailsValidation()
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = DateTime.UtcNow,
                Title = new string('a', 201), // Exceeds 200 char limit
                Description = "Valid Description"
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(TimelineItem.Title));
        }

        [Fact]
        public void TimelineItem_ExceedsDescriptionLength_FailsValidation()
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = DateTime.UtcNow,
                Title = "Valid Title",
                Description = new string('a', 1001) // Exceeds 1000 char limit
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(TimelineItem.Description));
        }

        [Theory]
        [InlineData("image")]
        [InlineData("text")]
        [InlineData("document")]
        public void TimelineItem_ValidFileTypes_PassValidation(string fileType)
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = DateTime.UtcNow,
                Title = "Test Item",
                Description = "Test Description",
                FileType = fileType
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Fact]
        public void TimelineItem_FileTypeExceedsLength_FailsValidation()
        {
            // Arrange
            var item = new TimelineItem
            {
                Date = DateTime.UtcNow,
                Title = "Test Item",
                Description = "Test Description",
                FileType = new string('a', 11) // Exceeds 10 char limit
            };

            // Act
            var validationResults = ValidateModel(item);

            // Assert
            validationResults.Should().ContainSingle()
                .Which.MemberNames.Should().Contain(nameof(TimelineItem.FileType));
        }

        [Fact]
        public void CreateTimelineItemDto_AllFieldsValid_PassesValidation()
        {
            // Arrange
            var dto = new CreateTimelineItemDto
            {
                Date = DateTime.UtcNow,
                Title = "Valid Title",
                Description = "Valid Description"
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().BeEmpty();
        }

        [Fact]
        public void CreateVisitorMessageDto_WhitespaceHandling_IsValid()
        {
            // Arrange
            var dto = new CreateVisitorMessageDto
            {
                Name = "  Test User  ",
                Email = "  test@example.com  ",
                Message = "  Test message  "
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().BeEmpty();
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