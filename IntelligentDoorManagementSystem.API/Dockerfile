# See https://aka.ms/customizecontainer to learn how to customize your debug container
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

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
COPY ["IntelligentDoorManagementSystem.API/appsettings.json", "./"]
COPY ["IntelligentDoorManagementSystem.API/appsettings.*.json", "./"]
ENV ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT:-Production}
ENV ASPNETCORE_URLS=http://+:8080;https://+:8081

USER 1001
ENTRYPOINT ["dotnet", "IntelligentDoorManagementSystem.API.dll"]