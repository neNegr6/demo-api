using System.Net;
using System.Net.Http.Json;
using DemoApi.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DemoApi.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ProjectsApiTests(WebApplicationFactory<Program> factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new { name = TestApi.Unique("project") });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsConflict()
    {
        var name = TestApi.Unique("duplicate");
        (await _client.PostAsJsonAsync("/api/projects", new { name })).EnsureSuccessStatusCode();

        var response = await _client.PostAsJsonAsync("/api/projects", new { name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_Unknown_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/projects/{int.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetStats_CountsTasksByStatusAndOverdue()
    {
        var project = await _client.CreateProjectAsync();
        await _client.CreateTaskAsync(project.Id, "Обычная");
        var started = await _client.CreateTaskAsync(project.Id, "В работе");
        (await _client.ChangeStatusAsync(started.Id, TaskItemStatus.InProgress)).EnsureSuccessStatusCode();
        // Срок переносим в прошлое через PUT: создать уже просроченную задачу сервис может не разрешить
        var overdue = await _client.CreateTaskAsync(project.Id, "Просрочена");
        (await _client.PutAsJsonAsync($"/api/tasks/{overdue.Id}", new
        {
            title = overdue.Title,
            dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
        })).EnsureSuccessStatusCode();

        var stats = await _client.GetFromJsonAsync<ProjectStats>($"/api/projects/{project.Id}/stats", TestApi.Json);

        Assert.Equal(new ProjectStats(project.Id, Total: 3, Todo: 2, InProgress: 1, Done: 0, Overdue: 1), stats);
    }

    [Fact]
    public async Task GetStats_UnknownProject_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/projects/{int.MaxValue}/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
