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
COPY ["IntelligentDoorManagementSystem.MLService/IntelligentDoorManagementSystem.MLService.csproj", "IntelligentDoorManagementSystem.MLService/"]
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

# Set environment variable for ML.NET
ENV MICROSOFTML_RESOURCE_PATH=/tmp/MLNET

# Create ML.NET directory with full permissions
RUN mkdir -p /tmp/MLNET && \
    chmod 777 /tmp/MLNET

# Create required directories with proper permissions
RUN mkdir -p /app/IntelligentDoorManagementSystem.MLService/ML/Data \
    /app/IntelligentDoorManagementSystem.MLService/ML/TempData

# Set permissions to allow ML.NET to download and create files
RUN chown -R 1001:1001 /app \
    /tmp/MLNET && \
    chmod -R 777 /app/IntelligentDoorManagementSystem.MLService/ML/Data \
    /app/IntelligentDoorManagementSystem.MLService/ML/TempData \
    /tmp/MLNET

USER 1001
ENTRYPOINT ["dotnet", "IntelligentDoorManagementSystem.API.dll"]