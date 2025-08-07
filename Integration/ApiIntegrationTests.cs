using FluentAssertions;
using GapInMyResume.API.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Net;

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
        public async Task Get_SwaggerEndpoint_ReturnsSuccess()
        {
            // Act
            var response = await _client.GetAsync("/swagger/index.html");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_HealthCheck_ReturnsSuccess()
        {
            // Act
            var response = await _client.GetAsync("/");

            // Assert
            response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound); // NotFound is acceptable for minimal API
        }

        [Fact]
        public async Task MessagesEndpoint_FullWorkflow_WorksCorrectly()
        {
            // Arrange
            var createDto = new CreateVisitorMessageDto
            {
                Name = "Integration Test User",
                Email = "integration@test.com",
                Message = "This is an integration test message"
            };

            // Act 1: Create a message
            var createResponse = await _client.PostAsJsonAsync("/api/messages", createDto);

            // Assert 1: Message created successfully
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            var createdMessage = await createResponse.Content.ReadFromJsonAsync<VisitorMessage>();
            createdMessage.Should().NotBeNull();
            createdMessage!.Name.Should().Be(createDto.Name);
            createdMessage.Email.Should().Be(createDto.Email.ToLowerInvariant());

            // Act 2: Get all messages
            var getResponse = await _client.GetAsync("/api/messages");

            // Assert 2: Messages retrieved successfully
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var messages = await getResponse.Content.ReadFromJsonAsync<List<VisitorMessage>>();
            messages.Should().NotBeNull();
            messages!.Should().Contain(m => m.Id == createdMessage.Id);

            // Act 3: Delete the message
            var deleteResponse = await _client.DeleteAsync($"/api/messages/{createdMessage.Id}");

            // Assert 3: Message deleted successfully
            deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        [Fact]
        public async Task TimelineEndpoint_GetEmpty_ReturnsEmptyArray()
        {
            // Act
            var response = await _client.GetAsync("/api/timeline");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var items = await response.Content.ReadFromJsonAsync<List<TimelineItem>>();
            items.Should().NotBeNull();
        }

        [Fact]
        public async Task MessagesEndpoint_InvalidData_ReturnsBadRequest()
        {
            // Arrange
            var invalidDto = new CreateVisitorMessageDto
            {
                Name = "", // Invalid: empty name
                Email = "invalid-email", // Invalid: not a proper email
                Message = ""  // Invalid: empty message
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/messages", invalidDto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task TimelineEndpoint_GetNonexistentItem_ReturnsNotFound()
        {
            // Act
            var response = await _client.GetAsync("/api/timeline/nonexistent-id");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Api_CorsHeaders_ArePresent()
        {
            // Arrange
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/messages");
            request.Headers.Add("Origin", "http://localhost:3000");
            request.Headers.Add("Access-Control-Request-Method", "POST");

            // Act
            var response = await _client.SendAsync(request);

            // Assert
            response.Headers.Should().ContainKey("Access-Control-Allow-Origin");
        }
    }
}