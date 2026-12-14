using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Controllers;
using TodoApi.Models;

namespace TodoApi.Tests;

public class TodoItemsControllerTests
{
    private static TodoContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TodoContext>()
            .UseInMemoryDatabase($"TodoControllerTestDb_{Guid.NewGuid()}")
            .Options;

        return new TodoContext(options);
    }

    [Fact]
    public async Task GetTodoItems_ReturnsAllItemsAsDtos()
    {
        // Arrange
        await using var context = CreateDbContext();
        context.TodoItems.AddRange(
            new TodoItem { Name = "Walk dog", IsComplete = false, Secret = "hidden" },
            new TodoItem { Name = "Write controller tests", IsComplete = true }
        );
        await context.SaveChangesAsync();

        var controller = new TodoItemsController(context);

        // Act
        var result = await controller.GetTodoItems();

        // Assert
        var items = Assert.IsAssignableFrom<IEnumerable<TodoItemDTO>>(result.Value);
        Assert.Equal(2, items.Count());
    }

    [Fact]
    public async Task GetTodoItem_ReturnsDto_WhenFound()
    {
        // Arrange
        await using var context = CreateDbContext();
        var entity = new TodoItem { Name = "Read docs", IsComplete = false };
        context.TodoItems.Add(entity);
        await context.SaveChangesAsync();

        var controller = new TodoItemsController(context);

        // Act
        var result = await controller.GetTodoItem(entity.Id);

        // Assert
        Assert.Null(result.Result);
        var dto = Assert.IsType<TodoItemDTO>(result.Value);
        Assert.Equal(entity.Id, dto.Id);
        Assert.Equal("Read docs", dto.Name);
    }

    [Fact]
    public async Task GetTodoItem_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var context = CreateDbContext();
        var controller = new TodoItemsController(context);

        // Act
        var result = await controller.GetTodoItem(999);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task PostTodoItem_PersistsItemAndReturnsCreatedAtAction()
    {
        // Arrange
        await using var context = CreateDbContext();
        var controller = new TodoItemsController(context);
        var input = new TodoItemDTO { Name = "Learn Controllers", IsComplete = false };

        // Act
        var result = await controller.PostTodoItem(input);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(TodoItemsController.GetTodoItem), createdResult.ActionName);

        var dto = Assert.IsType<TodoItemDTO>(createdResult.Value);
        Assert.Equal("Learn Controllers", dto.Name);

        var saved = await context.TodoItems.FindAsync(dto.Id);
        Assert.NotNull(saved);
        Assert.Null(saved.Secret);
    }

    [Fact]
    public async Task PutTodoItem_ReturnsBadRequest_WhenIdMismatch()
    {
        // Arrange
        await using var context = CreateDbContext();
        var controller = new TodoItemsController(context);
        var input = new TodoItemDTO { Id = 2, Name = "Mismatch", IsComplete = false };

        // Act
        var result = await controller.PutTodoItem(1, input);

        // Assert
        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task PutTodoItem_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var context = CreateDbContext();
        var controller = new TodoItemsController(context);
        var input = new TodoItemDTO { Id = 999, Name = "Missing", IsComplete = true };

        // Act
        var result = await controller.PutTodoItem(999, input);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PutTodoItem_UpdatesFieldsAndReturnsNoContent_WhenFound()
    {
        // Arrange
        await using var context = CreateDbContext();
        var entity = new TodoItem { Name = "Old name", IsComplete = false };
        context.TodoItems.Add(entity);
        await context.SaveChangesAsync();

        var controller = new TodoItemsController(context);
        var input = new TodoItemDTO { Id = entity.Id, Name = "New name", IsComplete = true };

        // Act
        var result = await controller.PutTodoItem(entity.Id, input);

        // Assert
        Assert.IsType<NoContentResult>(result);
        var updated = await context.TodoItems.FindAsync(entity.Id);
        Assert.NotNull(updated);
        Assert.Equal("New name", updated.Name);
        Assert.True(updated.IsComplete);
    }

    [Fact]
    public async Task DeleteTodoItem_RemovesItemAndReturnsNoContent_WhenFound()
    {
        // Arrange
        await using var context = CreateDbContext();
        var entity = new TodoItem { Name = "Delete me", IsComplete = false };
        context.TodoItems.Add(entity);
        await context.SaveChangesAsync();

        var controller = new TodoItemsController(context);

        // Act
        var result = await controller.DeleteTodoItem(entity.Id);

        // Assert
        Assert.IsType<NoContentResult>(result);
        Assert.Null(await context.TodoItems.FindAsync(entity.Id));
    }

    [Fact]
    public async Task DeleteTodoItem_ReturnsNotFound_WhenMissing()
    {
        // Arrange
        await using var context = CreateDbContext();
        var controller = new TodoItemsController(context);

        // Act
        var result = await controller.DeleteTodoItem(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
