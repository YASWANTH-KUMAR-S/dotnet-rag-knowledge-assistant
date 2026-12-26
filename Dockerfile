FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props RagAssistant.sln ./
COPY src/RagAssistant.Domain/RagAssistant.Domain.csproj src/RagAssistant.Domain/
COPY src/RagAssistant.Application/RagAssistant.Application.csproj src/RagAssistant.Application/
COPY src/RagAssistant.Infrastructure/RagAssistant.Infrastructure.csproj src/RagAssistant.Infrastructure/
COPY src/RagAssistant.Api/RagAssistant.Api.csproj src/RagAssistant.Api/
COPY tests/RagAssistant.UnitTests/RagAssistant.UnitTests.csproj tests/RagAssistant.UnitTests/
RUN dotnet restore RagAssistant.sln
COPY . .
RUN dotnet publish src/RagAssistant.Api/RagAssistant.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "RagAssistant.Api.dll"]
