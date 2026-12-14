using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TodoApi.Features.Todos;
using TodoApi.Infrastructure;

// WebApplicationBuilder 
var builder = WebApplication.CreateBuilder(args);

// DI registration
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TodoDb>(opt => opt.UseInMemoryDatabase("TodoList"));

// WebApplication
var app = builder.Build();

// Configure the HTTP request pipeline.
// http://localhost:5033/openapi/v1.json
// http://localhost:5033/scalar/v1
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapTodoEndpoints();

app.Run();
