using System.Reflection;
using BlaizioNw.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var version = typeof(DocStore).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

if (args.Contains("--version"))
{
    Console.WriteLine(version);
    return;
}

if (args.Contains("--help") || args.Contains("-h"))
{
    Console.WriteLine($$"""
        blaizio-mcp {{version}}: an MCP server (stdio) with BlaizioNw's component reference and guides.

        Add it to your coding assistant, for example Claude Code:
          claude mcp add blaizio -- dnx BlaizioNw.Mcp --prerelease --yes
        or an mcp.json / .vscode/mcp.json:
          { "servers": { "blaizio": { "type": "stdio", "command": "dnx", "args": ["BlaizioNw.Mcp", "--prerelease", "--yes"] } } }

        Tools: get_overview, list_components, get_component, search_docs, get_guide.
        """);
    return;
}

var builder = Host.CreateApplicationBuilder(args);
// stdout carries the protocol: every log line goes to stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddSingleton(_ => DocStore.Load());
builder.Services
    .AddMcpServer(o =>
    {
        o.ServerInfo = new() { Name = "blaizio", Title = "BlaizioNw docs", Version = version };
        o.ServerInstructions =
            "BlaizioNw is a C# component library for NetWasm.UI (WebAssembly, no Blazor, no Razor). Before writing " +
            "BlaizioNw code, call get_overview once, then get_component for each component you use: only the " +
            "parameters in its reference exist, and its demo source shows the composition that works.";
    })
    .WithStdioServerTransport()
    .WithTools<BlaizioTools>()
    .WithResources<BlaizioResources>();

await builder.Build().RunAsync();
