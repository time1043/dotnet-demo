using Microsoft.EntityFrameworkCore;
using TodoApi.Features.Todos;

namespace TodoApi.Infrastructure;

// Microsoft.EntityFrameworkCore.DbContext
public class TodoDb : DbContext
{
    public TodoDb(DbContextOptions<TodoDb> options)
        : base(options) { }

    public DbSet<Todo> Todos => Set<Todo>();
}
