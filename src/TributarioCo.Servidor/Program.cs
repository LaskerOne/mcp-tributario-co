using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TributarioCo.Dominio;
using TributarioCo.Servidor;

var builder = Host.CreateApplicationBuilder(args);

// En transporte stdio, stdout es el canal del protocolo: cualquier log que
// caiga ahí corrompe los mensajes JSON-RPC. Todo el log va a stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<IFuenteTrm, FuenteTrmDatosAbiertos>(http =>
{
    http.BaseAddress = new Uri("https://www.datos.gov.co/");
    http.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync().ConfigureAwait(false);
