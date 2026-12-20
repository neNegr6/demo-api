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
    public async Task Rename_ChangesName()
    {
        var project = await _client.CreateProjectAsync();
        var name = TestApi.Unique("renamed");

        var response = await _client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Читаем проект заново: новое имя должно сохраниться, остальные поля не меняются
        var saved = await _client.GetFromJsonAsync<Project>($"/api/projects/{project.Id}", TestApi.Json);
        Assert.Equal(project with { Name = name }, saved);
    }

    [Fact]
    public async Task Rename_NameTaken_ReturnsConflict()
    {
        var first = await _client.CreateProjectAsync();
        var second = await _client.CreateProjectAsync();

        var response = await _client.PutAsJsonAsync($"/api/projects/{second.Id}", new { name = first.Name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Rename_SameName_ReturnsOk()
    {
        var project = await _client.CreateProjectAsync();

        var response = await _client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = project.Name });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Rename_EmptyName_ReturnsBadRequest()
    {
        var project = await _client.CreateProjectAsync();

        var response = await _client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rename_Unknown_ReturnsNotFound()
    {
        var response = await _client.PutAsJsonAsync($"/api/projects/{int.MaxValue}", new { name = TestApi.Unique("renamed") });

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
