FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Task Manager/Task Manager.csproj", "Task Manager/"]
RUN dotnet restore "Task Manager/Task Manager.csproj"
COPY . .
WORKDIR "/src/Task Manager"
RUN dotnet build "Task Manager.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Task Manager.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Task Manager.dll"]
