#!/bin/bash

# AdRedis Run Script for Linux/macOS
# Starts both server and client

CONFIGURATION="Release"
PORT=5001
SERVER_ONLY=false
CLIENT_ONLY=false

# Parse command line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --config)
            CONFIGURATION="$2"
            shift 2
            ;;
        --port)
            PORT="$2"
            shift 2
            ;;
        --server-only)
            SERVER_ONLY=true
            shift
            ;;
        --client-only)
            CLIENT_ONLY=true
            shift
            ;;
        *)
            echo "Unknown option: $1"
            echo "Usage: $0 [--config Release|Debug] [--port PORT] [--server-only|--client-only]"
            exit 1
            ;;
    esac
done

# Validate configuration
if [[ "$CONFIGURATION" != "Debug" && "$CONFIGURATION" != "Release" ]]; then
    echo "ERROR: Configuration must be 'Debug' or 'Release'"
    exit 1
fi

if [[ "$SERVER_ONLY" == true && "$CLIENT_ONLY" == true ]]; then
    echo "ERROR: Cannot use both --server-only and --client-only"
    exit 1
fi

echo "========================================"
echo "AdRedis Startup Script for Linux/macOS"
echo "========================================"
echo ""
echo "Configuration: $CONFIGURATION"
echo "Port: $PORT"
echo ""

# Function to display quick start guide
show_quick_start() {
    echo "QUICK START GUIDE:"
    echo ""
    echo "1. Wait for the server to display 'EventLoopServer started...'"
    echo "2. The client will connect automatically after 2 seconds"
    echo "3. Try these commands:"
    echo "   SET mykey myvalue"
    echo "   GET mykey"
    echo "   SET counter 42"
    echo "   GET counter"
    echo "4. Type 'exit' to close the client"
    echo ""
    echo "Press Ctrl+C to shut down the server."
    echo ""
}

# Function to start server
start_server() {
    echo "Starting AdRedis Server on port $PORT..." | tee /tmp/adredis_startup.log
    echo "" | tee -a /tmp/adredis_startup.log
    
    if command -v gnome-terminal &> /dev/null; then
        # Linux with GNOME Terminal
        gnome-terminal -- bash -c "
            echo '========================================'
            echo 'AdRedis Server'
            echo '========================================'
            echo ''
            echo 'Starting server...'
            echo ''
            dotnet run --project AdRedis.Server -c $CONFIGURATION
            echo ''
            echo 'Server stopped. Press Enter to close this window...'
            read
        "
        echo "? Server window opened"
    elif command -v xterm &> /dev/null; then
        # Fallback to xterm
        xterm -e "
            echo '========================================'
            echo 'AdRedis Server'
            echo '========================================'
            echo ''
            echo 'Starting server...'
            echo ''
            dotnet run --project AdRedis.Server -c $CONFIGURATION
            echo ''
            echo 'Server stopped. Press Enter to close this window...'
            read
        " &
        echo "? Server window opened"
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        # macOS - use Terminal.app
        osascript -e "
            tell application \"Terminal\"
                activate
                do script \"clear; echo '========================================'; echo 'AdRedis Server'; echo '========================================'; echo ''; echo 'Starting server...'; echo ''; cd \\\"$(pwd)\\\"; dotnet run --project AdRedis.Server -c $CONFIGURATION\"
            end tell
        "
        echo "? Server window opened in Terminal.app"
    else
        # Fallback: start in background
        echo "Note: No terminal multiplexer found, starting server in background..."
        dotnet run --project AdRedis.Server -c $CONFIGURATION &
        SERVER_PID=$!
        echo "? Server started (PID: $SERVER_PID)"
    fi
}

# Function to start client
start_client() {
    # Give server time to start
    echo "Waiting for server to start..."
    sleep 2
    
    echo "Starting AdRedis Client..." | tee -a /tmp/adredis_startup.log
    echo "" | tee -a /tmp/adredis_startup.log
    
    if command -v gnome-terminal &> /dev/null; then
        # Linux with GNOME Terminal
        gnome-terminal -- bash -c "
            echo '========================================'
            echo 'AdRedis Client'
            echo '========================================'
            echo ''
            echo 'Connecting to server...'
            echo ''
            dotnet run --project AdRedis.Client -c $CONFIGURATION
            echo ''
            echo 'Client closed. Press Enter to close this window...'
            read
        "
        echo "? Client window opened"
    elif command -v xterm &> /dev/null; then
        # Fallback to xterm
        xterm -e "
            echo '========================================'
            echo 'AdRedis Client'
            echo '========================================'
            echo ''
            echo 'Connecting to server...'
            echo ''
            dotnet run --project AdRedis.Client -c $CONFIGURATION
            echo ''
            echo 'Client closed. Press Enter to close this window...'
            read
        " &
        echo "? Client window opened"
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        # macOS - use Terminal.app
        osascript -e "
            tell application \"Terminal\"
                activate
                do script \"clear; echo '========================================'; echo 'AdRedis Client'; echo '========================================'; echo ''; echo 'Connecting to server...'; echo ''; cd \\\"$(pwd)\\\"; dotnet run --project AdRedis.Client -c $CONFIGURATION\"
            end tell
        "
        echo "? Client window opened in Terminal.app"
    else
        # Fallback: run in foreground
        echo "Note: No terminal multiplexer found, starting client in foreground..."
        dotnet run --project AdRedis.Client -c $CONFIGURATION
    fi
}

echo "========================================"

# Start server
if [[ "$CLIENT_ONLY" != true ]]; then
    start_server
fi

# Start client
if [[ "$SERVER_ONLY" != true ]]; then
    start_client
fi

echo "========================================"
echo "Startup completed!"
echo "========================================"
echo ""

if [[ "$SERVER_ONLY" != true ]]; then
    show_quick_start
fi

echo ""
