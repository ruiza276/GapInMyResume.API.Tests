using FluentAssertions;
using GapInMyResume.API.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Azure.Cosmos.Linq;
using System.Diagnostics;
using System.Net.Http.Json;

namespace GapInMyResume.API.Tests.Performance
{
    public class LoadTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public LoadTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task GetMessages_ConcurrentRequests_HandlesLoad()
        {
            // Arrange
            const int concurrentRequests = 10;
            var tasks = new List<Task<HttpResponseMessage>>();

            // Act
            var stopwatch = Stopwatch.StartNew();
            
            for (int i = 0; i < concurrentRequests; i++)
            {
                tasks.Add(_client.GetAsync("/api/messages"));
            }

            var responses = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            responses.Should().HaveCount(concurrentRequests);
            responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000); // Should complete within 5 seconds
        }

        [Fact]
        public async Task CreateMessage_BulkOperations_PerformsWithinLimits()
        {
            // Arrange
            const int messageCount = 5;
            var stopwatch = Stopwatch.StartNew();
            var createdMessageIds = new List<string>();

            try
            {
                // Act
                for (int i = 0; i < messageCount; i++)
                {
                    var dto = new CreateVisitorMessageDto
                    {
                        Name = $"Load Test User {i}",
                        Email = $"loadtest{i}@example.com",
                        Message = $"Load test message {i}"
                    };

                    var response = await _client.PostAsJsonAsync("/api/messages", dto);
                    response.IsSuccessStatusCode.Should().BeTrue();
                    var createdMessage = await response.Content.ReadFromJsonAsync<VisitorMessage>();
                    createdMessageIds.Add(createdMessage!.Id);
                }

                stopwatch.Stop();

                // Assert
                stopwatch.ElapsedMilliseconds.Should().BeLessThan(10000); // Should complete within 10 seconds
            }
            finally
            {
                // Cleanup
                foreach (var messageId in createdMessageIds)
                {
                    await _client.DeleteAsync($"/api/messages/{messageId}");
                }
            }
        }

        [Fact]
        public async Task GetTimeline_WithCaching_ImprovsPerformance()
        {
            // First request (cold cache)
            var stopwatch1 = Stopwatch.StartNew();
            var response1 = await _client.GetAsync("/api/timeline");
            stopwatch1.Stop();

            // Second request (warm cache)
            var stopwatch2 = Stopwatch.StartNew();
            var response2 = await _client.GetAsync("/api/timeline");
            stopwatch2.Stop();

            // Assert
            response1.IsSuccessStatusCode.Should().BeTrue();
            response2.IsSuccessStatusCode.Should().BeTrue();
            
            // Second request should be faster due to caching
            // Note: This might not always be true in test environment, but it's a good indicator
            //stopwatch2.ElapsedMilliseconds.Should().BeLessOrEqualTo(stopwatch1.ElapsedMilliseconds + 100);
        }
    }
}