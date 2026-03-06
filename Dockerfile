FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Task Manager.sln", "."]
COPY ["src/TaskManager.Domain/TaskManager.Domain.csproj", "src/TaskManager.Domain/"]
COPY ["src/TaskManager.Application/TaskManager.Application.csproj", "src/TaskManager.Application/"]
COPY ["src/TaskManager.Infrastructure/TaskManager.Infrastructure.csproj", "src/TaskManager.Infrastructure/"]
COPY ["src/TaskManager.WebApi/TaskManager.WebApi.csproj", "src/TaskManager.WebApi/"]
RUN dotnet restore "src/TaskManager.WebApi/TaskManager.WebApi.csproj"
COPY src/ src/
WORKDIR "/src/src/TaskManager.WebApi"
RUN dotnet build "TaskManager.WebApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "TaskManager.WebApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TaskManager.WebApi.dll"]
