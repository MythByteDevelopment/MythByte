FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG VERSION=0.0.0-dev
WORKDIR /src
COPY Directory.Build.props ./
COPY src/MythByte.Domain/MythByte.Domain.csproj src/MythByte.Domain/
COPY src/MythByte.Shared/MythByte.Shared.csproj src/MythByte.Shared/
COPY src/MythByte.Rules/MythByte.Rules.csproj src/MythByte.Rules/
COPY src/MythByte.Application/MythByte.Application.csproj src/MythByte.Application/
COPY src/MythByte.Infrastructure/MythByte.Infrastructure.csproj src/MythByte.Infrastructure/
COPY tools/MythByte.DiscordBot/MythByte.DiscordBot.csproj tools/MythByte.DiscordBot/
RUN dotnet restore tools/MythByte.DiscordBot/MythByte.DiscordBot.csproj
COPY src/ src/
COPY tools/MythByte.DiscordBot/ tools/MythByte.DiscordBot/
RUN dotnet publish tools/MythByte.DiscordBot/MythByte.DiscordBot.csproj -c Release -o /app/publish --no-restore -p:Version=${VERSION}

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "MythByte.DiscordBot.dll"]
