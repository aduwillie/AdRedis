#!/bin/bash

# AdRedis Setup Script for Linux/macOS
# This script handles all installation details and build verification

set -e  # Exit on first error

CLEAN=false
CONFIGURATION="Release"

# Parse command line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --clean)
            CLEAN=true
            shift
            ;;
        --config)
            CONFIGURATION="$2"
            shift 2
            ;;
        *)
            echo "Unknown option: $1"
            echo "Usage: $0 [--clean] [--config Release|Debug]"
            exit 1
            ;;
    esac
done

echo "========================================"
echo "AdRedis Setup Script for Linux/macOS"
echo "========================================"
echo ""

# Check if .NET SDK is installed
echo "Checking for .NET 10 SDK..."
if ! command -v dotnet &> /dev/null; then
    echo "ERROR: .NET SDK not found!"
    echo "Please install .NET 10 SDK from: https://dotnet.microsoft.com/download/dotnet/10.0"
    exit 1
fi

DOTNET_VERSION=$(dotnet --version)
echo ".NET version: $DOTNET_VERSION"
echo ""

# Check if we need .NET 10
if [[ ! $DOTNET_VERSION =~ ^10\. ]]; then
    echo "WARNING: Found .NET $DOTNET_VERSION, but .NET 10 is recommended"
    echo "         You may still be able to build if .NET 10 is also installed"
    echo ""
fi

# Clean previous builds if requested
if [ "$CLEAN" = true ]; then
    echo "Cleaning previous builds..."
    dotnet clean -c "$CONFIGURATION" -v minimal
    echo "Clean completed successfully."
    echo ""
fi

# Restore NuGet packages
echo "Restoring NuGet packages..."
dotnet restore
echo "Packages restored successfully."
echo ""

# Build the solution
echo "Building AdRedis solution in $CONFIGURATION mode..."
dotnet build -c "$CONFIGURATION" --no-restore -v minimal
echo "Build completed successfully."
echo ""

# Verify build output
echo "Verifying build outputs..."
SERVER_OUTPUT="./AdRedis.Server/bin/$CONFIGURATION/net10.0/AdRedis.Server.dll"
CLIENT_OUTPUT="./AdRedis.Client/bin/$CONFIGURATION/net10.0/AdRedis.Client.dll"

if [ -f "$SERVER_OUTPUT" ]; then
    echo "? Server build verified: $SERVER_OUTPUT"
else
    echo "? Server build not found!"
    exit 1
fi

if [ -f "$CLIENT_OUTPUT" ]; then
    echo "? Client build verified: $CLIENT_OUTPUT"
else
    echo "? Client build not found!"
    exit 1
fi

echo ""
echo "========================================"
echo "Setup completed successfully!"
echo "========================================"
echo ""
echo "Next steps:"
echo "1. Start the server (in Terminal 1):"
echo "   dotnet run --project AdRedis.Server -c $CONFIGURATION"
echo ""
echo "2. Start the client (in Terminal 2):"
echo "   dotnet run --project AdRedis.Client -c $CONFIGURATION"
echo ""
echo "Or use the run.sh script to start both automatically:"
echo "   ./run.sh"
echo ""
