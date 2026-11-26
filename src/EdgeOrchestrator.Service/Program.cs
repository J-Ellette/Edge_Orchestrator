using EdgeOrchestrator.Service;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "EdgeOrchestrator");
builder.Services.AddSingleton<EdgeOrchestrator.Service.PolicyEngine>();
builder.Services.AddSingleton<EdgeOrchestrator.Service.AuditStore>();
builder.Services.AddSingleton<EdgeOrchestrator.Service.NamedPipeServer>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
