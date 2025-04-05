FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5227
EXPOSE 7016

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["IntelligentDoorManagementSystem.API/IntelligentDoorManagementSystem.API.csproj", "IntelligentDoorManagementSystem.API/"]
COPY ["IntelligentDoorManagementSystem.BusinessLogicLayer/IntelligentDoorManagementSystem.BusinessLogicLayer.csproj", "IntelligentDoorManagementSystem.BusinessLogicLayer/"]
COPY ["IntelligentDoorManagementSystem.DataAccessLayer/IntelligentDoorManagementSystem.DataAccessLayer.csproj", "IntelligentDoorManagementSystem.DataAccessLayer/"]
RUN dotnet restore "./IntelligentDoorManagementSystem.API/IntelligentDoorManagementSystem.API.csproj"
COPY . .
WORKDIR "/src/IntelligentDoorManagementSystem.API"
RUN dotnet build "./IntelligentDoorManagementSystem.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./IntelligentDoorManagementSystem.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

COPY ["IntelligentDoorManagementSystem.API/Templates", "/app/Templates"]

ENV ASPNETCORE_URLS=http://+:5227;https://+:7016
ENV ASPNETCORE_ENVIRONMENT=Production

COPY ["IntelligentDoorManagementSystem.API/appsettings.json", "/app/"]
COPY ["IntelligentDoorManagementSystem.API/appsettings.Production.json", "/app/"]
ENTRYPOINT ["dotnet", "IntelligentDoorManagementSystem.API.dll"]