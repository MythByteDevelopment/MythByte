using Microsoft.Extensions.DependencyInjection;

namespace MythByte.Infrastructure.ContentLoading;

public static class ContentStartup
{
    public static GameContent ValidateContent(this IServiceProvider services) => services.GetRequiredService<GameContent>();
}
