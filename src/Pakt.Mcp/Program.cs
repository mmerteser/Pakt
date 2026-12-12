using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Pakt.Mcp;

var builder = Host.CreateApplicationBuilder(args);

// stdout carries the MCP protocol; every log line goes to stderr.
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddPaktEngine()
    .AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "pakt", Title = "Pakt", Version = ServerInfo.Version };
        options.ServerInstructions = ServerInfo.Instructions;
    })
    .WithStdioServerTransport()
    .WithPaktCapabilities();

await builder.Build().RunAsync();
