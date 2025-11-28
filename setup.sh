#!/bin/bash

echo "MongoDB to AWS Data Lake Migration - Setup Script"
echo "=================================================="
echo ""

# Check if .NET SDK is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ .NET SDK is not installed"
    echo "Please install .NET 8.0 SDK from https://dotnet.microsoft.com/download"
    exit 1
fi

echo "✓ .NET SDK found: $(dotnet --version)"

# Check if AWS CLI is installed
if ! command -v aws &> /dev/null; then
    echo "⚠️  AWS CLI is not installed (optional but recommended)"
    echo "Install from: https://aws.amazon.com/cli/"
else
    echo "✓ AWS CLI found: $(aws --version)"
fi

# Create appsettings.json if it doesn't exist
if [ ! -f "MongoToAwsDataLake/appsettings.json" ]; then
    echo ""
    echo "Creating appsettings.json from template..."
    cp MongoToAwsDataLake/appsettings.example.json MongoToAwsDataLake/appsettings.json
    echo "✓ appsettings.json created"
    echo ""
    echo "⚠️  Please edit MongoToAwsDataLake/appsettings.json with your configuration:"
    echo "   - MongoDB connection details"
    echo "   - AWS S3 bucket name and region"
else
    echo "✓ appsettings.json already exists"
fi

# Restore dependencies
echo ""
echo "Restoring NuGet packages..."
cd MongoToAwsDataLake
dotnet restore

if [ $? -eq 0 ]; then
    echo "✓ Dependencies restored successfully"
else
    echo "❌ Failed to restore dependencies"
    exit 1
fi

# Build the project
echo ""
echo "Building the project..."
dotnet build -c Release

if [ $? -eq 0 ]; then
    echo "✓ Build successful"
else
    echo "❌ Build failed"
    exit 1
fi

echo ""
echo "=================================================="
echo "Setup Complete!"
echo "=================================================="
echo ""
echo "Next steps:"
echo "1. Configure your settings in: MongoToAwsDataLake/appsettings.json"
echo "2. Ensure AWS credentials are configured (aws configure)"
echo "3. Run the migration: cd MongoToAwsDataLake && dotnet run"
echo ""
