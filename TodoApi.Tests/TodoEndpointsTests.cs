using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TodoApi.Features.Todos;
using TodoApi.Infrastructure;

namespace TodoApi.Tests;

public class TodoEndpointsTests
{
    private static TodoDb CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TodoDb>()
            .UseInMemoryDatabase($"TodoTestDb_{Guid.NewGuid()}")
            .Options;

        return new TodoDb(options);
    }

    [Fact]
    public async Task GetAllTodos_ReturnsOkOfTodosResult()
    {
        // Arrange
        await using var db = CreateDbContext();
        db.Todos.AddRange(
            new Todo { Name = "Walk dog", IsComplete = false, Secret = "hidden" },
            new Todo { Name = "Write tests", IsComplete = true }
        );
        await db.SaveChangesAsync();

        // Act
        var result = await TodoEndpoints.GetAllTodos(db);

        // Assert
        var okResult = Assert.IsType<Ok<TodoItemDTO[]>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(2, okResult.Value.Length);
    }

    [Fact]
    public async Task GetCompleteTodos_ReturnsOnlyCompletedTodos()
    {
        // Arrange
        await using var db = CreateDbContext();
        db.Todos.AddRange(
            new Todo { Name = "Pending", IsComplete = false },
            new Todo { Name = "Done", IsComplete = true }
        );
        await db.SaveChangesAsync();

        // Act
        var result = await TodoEndpoints.GetCompleteTodos(db);

        // Assert
        var okResult = Assert.IsType<Ok<List<TodoItemDTO>>>(result);
        Assert.NotNull(okResult.Value);
        var todo = Assert.Single(okResult.Value);
        Assert.Equal("Done", todo.Name);
        Assert.True(todo.IsComplete);
    }

    [Fact]
    public async Task GetTodo_ReturnsOk_WhenFound()
    {
        // Arrange
        await using var db = CreateDbContext();
        var entity = new Todo { Name = "Read docs", IsComplete = false };
        db.Todos.Add(entity);
        await db.SaveChangesAsync();

        // Act
        var result = await TodoEndpoints.GetTodo(entity.Id, db);

        // Assert
        var okResult = Assert.IsType<Ok<TodoItemDTO>>(result);
        Assert.NotNull(okResult.Value);
        Assert.Equal(entity.Id, okResult.Value.Id);
        Assert.Equal("Read docs", okResult.Value.Name);
    }

    [Fact]
    public async Task GetTodo_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var db = CreateDbContext();

        // Act
        var result = await TodoEndpoints.GetTodo(999, db);

        // Assert
        Assert.IsType<NotFound>(result);
    }

    [Fact]
    public async Task CreateTodo_PersistsItemAndReturnsCreated()
    {
        // Arrange
        await using var db = CreateDbContext();
        var input = new TodoItemDTO { Name = "Learn Minimal API", IsComplete = false };

        // Act
        var result = await TodoEndpoints.CreateTodo(input, db);

        // Assert
        var createdResult = Assert.IsType<Created<TodoItemDTO>>(result);
        Assert.NotNull(createdResult.Value);
        Assert.Equal($"/todoitems/{createdResult.Value.Id}", createdResult.Location);
        Assert.Equal("Learn Minimal API", createdResult.Value.Name);

        var saved = await db.Todos.FindAsync(createdResult.Value.Id);
        Assert.NotNull(saved);
        Assert.Null(saved.Secret);
    }

    [Fact]
    public async Task UpdateTodo_UpdatesFieldsAndReturnsNoContent_WhenFound()
    {
        // Arrange
        await using var db = CreateDbContext();
        var entity = new Todo { Name = "Old name", IsComplete = false };
        db.Todos.Add(entity);
        await db.SaveChangesAsync();

        var input = new TodoItemDTO { Name = "New name", IsComplete = true };

        // Act
        var result = await TodoEndpoints.UpdateTodo(entity.Id, input, db);

        // Assert
        Assert.IsType<NoContent>(result);
        var updated = await db.Todos.FindAsync(entity.Id);
        Assert.NotNull(updated);
        Assert.Equal("New name", updated.Name);
        Assert.True(updated.IsComplete);
    }

    [Fact]
    public async Task UpdateTodo_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var db = CreateDbContext();
        var input = new TodoItemDTO { Name = "Missing", IsComplete = true };

        // Act
        var result = await TodoEndpoints.UpdateTodo(999, input, db);

        // Assert
        Assert.IsType<NotFound>(result);
    }

    [Fact]
    public async Task PatchTodo_OnlyUpdatesProvidedFields()
    {
        // Arrange
        await using var db = CreateDbContext();
        var entity = new Todo { Name = "Keep name", IsComplete = false };
        db.Todos.Add(entity);
        await db.SaveChangesAsync();

        var patch = new TodoPatchDto { IsComplete = true };

        // Act
        var result = await TodoEndpoints.PatchTodo(entity.Id, patch, db);

        // Assert
        Assert.IsType<NoContent>(result);
        var updated = await db.Todos.FindAsync(entity.Id);
        Assert.NotNull(updated);
        Assert.Equal("Keep name", updated.Name);
        Assert.True(updated.IsComplete);
    }

    [Fact]
    public async Task DeleteTodo_RemovesItemAndReturnsNoContent_WhenFound()
    {
        // Arrange
        await using var db = CreateDbContext();
        var entity = new Todo { Name = "Delete me", IsComplete = false };
        db.Todos.Add(entity);
        await db.SaveChangesAsync();

        // Act
        var result = await TodoEndpoints.DeleteTodo(entity.Id, db);

        // Assert
        Assert.IsType<NoContent>(result);
        Assert.Null(await db.Todos.FindAsync(entity.Id));
    }

    [Fact]
    public async Task DeleteTodo_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var db = CreateDbContext();

        // Act
        var result = await TodoEndpoints.DeleteTodo(999, db);

        // Assert
        Assert.IsType<NotFound>(result);
    }
}
