using Microsoft.Extensions.DependencyInjection;
using MythByte.MapTool;

using var services = new ServiceCollection()
    .RegisterMapTool()
    .BuildServiceProvider();

return await services.GetRequiredService<CommandLine>().RunAsync(args, Console.Out);
