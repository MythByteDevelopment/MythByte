using Microsoft.AspNetCore.SignalR;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.API.Live;

public class LiveErrorFilter(LanguageCatalog texts, ILogger<LiveErrorFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(invocationContext);
        }
        catch (Exception exception)
        {
            var text = TextErrors.TextOf(exception);
            if (text is null)
                logger.LogError(exception, "Unhandled exception for live method {Method}", invocationContext.HubMethodName);

            text ??= ApiMessages.UnexpectedError;
            return ApiResponse<object>.Fail(text, texts.InEnglish(text));
        }
    }
}
