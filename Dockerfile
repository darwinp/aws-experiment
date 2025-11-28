FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY MongoToAwsDataLake/*.csproj MongoToAwsDataLake/
RUN dotnet restore MongoToAwsDataLake/MongoToAwsDataLake.csproj

# Copy source code and build
COPY MongoToAwsDataLake/ MongoToAwsDataLake/
WORKDIR /src/MongoToAwsDataLake
RUN dotnet build -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Create runtime image
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=publish /app/publish .

# Copy configuration template
COPY MongoToAwsDataLake/appsettings.example.json ./appsettings.example.json

ENTRYPOINT ["dotnet", "MongoToAwsDataLake.dll"]
