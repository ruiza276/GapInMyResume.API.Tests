using FluentAssertions;
using GapInMyResume.API.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Net;
using System.Text;

namespace GapInMyResume.API.Tests.Integration
{
    public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public ApiIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task MessagesEndpoint_CreateWithValidation_RespectsLimits()
        {
            // Test name length validation
            var longNameDto = new CreateVisitorMessageDto
            {
                Name = new string('a', 101), // Exceeds 100 char limit
                Email = "test@example.com",
                Message = "Test message"
            };

            var response = await _client.PostAsJsonAsync("/api/messages", longNameDto);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Test email length validation
            var longEmailDto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = new string('a', 190) + "@example.com", // Exceeds 200 char limit
                Message = "Test message"
            };

            response = await _client.PostAsJsonAsync("/api/messages", longEmailDto);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task MessagesEndpoint_StatsEndpoint_ReturnsCorrectStructure()
        {
            // Act
            var response = await _client.GetAsync("/api/messages/stats");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var statsJson = await response.Content.ReadAsStringAsync();
            statsJson.Should().Contain("TotalMessages");
            statsJson.Should().Contain("UnreadMessages");
            statsJson.Should().Contain("MessagesThisWeek");
            statsJson.Should().Contain("MessagesThisMonth");
        }

        [Fact]
        public async Task TimelineEndpoint_GetByDate_HandlesValidAndInvalidDates()
        {
            // Test valid date format
            var validDate = "2024-01-15";
            var response = await _client.GetAsync($"/api/timeline/date/{validDate}");
            response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);

            // Test invalid date format
            var invalidDate = "not-a-date";
            response = await _client.GetAsync($"/api/timeline/date/{invalidDate}");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task FilesEndpoint_GetContainerInfo_ReturnsExpectedStructure()
        {
            // Test images container
            var response = await _client.GetAsync("/api/files/info/images");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("containerName");
            content.Should().Contain("maxFileSize");
            content.Should().Contain("allowedTypes");

            // Test invalid container
            response = await _client.GetAsync("/api/files/info/invalid");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Api_ResponseHeaders_ContainCacheControl()
        {
            // Test timeline endpoint caching
            var response = await _client.GetAsync("/api/timeline");
            response.Headers.CacheControl?.MaxAge.Should().BeGreaterThan(TimeSpan.Zero);

            // Test messages endpoint caching
            response = await _client.GetAsync("/api/messages");
            response.Headers.CacheControl?.MaxAge.Should().BeGreaterThan(TimeSpan.Zero);
        }

        [Fact]
        public async Task Api_ErrorHandling_ReturnsConsistentFormat()
        {
            // Test 404 for non-existent timeline item
            var response = await _client.GetAsync("/api/timeline/non-existent-id");
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Test 404 for non-existent message
            response = await _client.DeleteAsync("/api/messages/non-existent-id");
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task MessagesEndpoint_MarkAsRead_ReturnsSuccess()
        {
            // Create a message first
            var createDto = new CreateVisitorMessageDto
            {
                Name = "Test User",
                Email = "test@example.com",
                Message = "Test message for mark as read"
            };

            var createResponse = await _client.PostAsJsonAsync("/api/messages", createDto);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            
            var createdMessage = await createResponse.Content.ReadFromJsonAsync<VisitorMessage>();
            
            // Mark as read
            var markReadResponse = await _client.PutAsync($"/api/messages/{createdMessage!.Id}/mark-read", null);
            markReadResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            // Clean up
            await _client.DeleteAsync($"/api/messages/{createdMessage.Id}");
        }
    }
}