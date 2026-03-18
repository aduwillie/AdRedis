# AdRedis

A lightweight, in-memory data store inspired by Redis, built with .NET 10. AdRedis provides fast key-value storage with persistence through an Append-Only File (AOF) and supports a simple command protocol for client-server communication.

## Table of Contents

- [Features](#features)
- [Architecture](#architecture)
- [Installation](#installation)
  - [Prerequisites](#prerequisites)
  - [Windows Setup (PowerShell)](#windows-setup-powershell)
  - [Linux/macOS Setup (Bash)](#linuxmacos-setup-bash)
- [Quick Start](#quick-start)
- [Building the Project](#building-the-project)
- [Running the Server](#running-the-server)
- [Running the Client](#running-the-client)
- [Command Examples](#command-examples)
- [Project Structure](#project-structure)

## Features

- **Fast Key-Value Storage**: In-memory hash table with progressive resizing
- **Persistence**: Append-Only File (AOF) for data durability
- **Event Loop Architecture**: Non-blocking socket-based server for handling multiple concurrent connections
- **Command Parser**: Lexer and parser for a simple command language (SET, GET operations)
- **Type Support**: String, integer, and boolean value types
- **Progressive Rehashing**: Efficient hash table resizing without blocking operations

## Architecture

AdRedis follows a layered architecture with clear separation of concerns:

### Core Components

#### 1. **Server Layer** (`AdRedis.Server`)
   - **EventLoopServer**: Non-blocking event loop using `Socket.Select` for handling multiple concurrent connections
   - **ConnectionState**: Manages individual client connections with buffering and message parsing
   - Lightweight and scalable alternative to traditional thread-per-connection model

#### 2. **Parser & Command Processing**
   - **Tokenizer (Lexer)**: Converts raw input strings into tokens (Text, Number, EOF)
   - **Parser**: Builds Abstract Syntax Trees (AST) from tokens
   - **Executor**: Executes AST nodes and produces responses
   - Supports `SET` and `GET` commands with automatic type inference (text, numbers, booleans)

#### 3. **Data Structure Layer** (`AdRedis.DataStructures`)
   - **ProgressiveHashTable**: Core data storage with intelligent resizing
     - Implements incremental rehashing to avoid long pause times
     - Maintains both active and new bucket arrays during resize operations
     - Rehashes one bucket per operation (insert, find, remove) for progressive migration
   - **IntrusiveNode**: Doubly-linked list nodes for hash collision chaining
   - Load factor threshold of 0.75 triggers automatic resizing

#### 4. **Persistence Layer** (`AdRedis.DataStructures/Aof`)
   - **AofWriter**: Appends SET and DEL commands to a persistent file
   - **AofReader**: Replays AOF commands on startup to restore state
   - Data persisted to: `%AppData%\AdRedis\data.aof`
   - Ensures durability across server restarts

#### 5. **Client Layer** (`AdRedis.Client`)
   - **Client**: Async TCP client for communicating with the server
   - Supports pipelined requests for efficient batch operations
   - Interactive command-line interface for manual testing
   - Handles multiple commands in a single request separated by semicolons

#### 6. **Utilities** (`AdRedis.Util`)
   - **StreamExtensions**: Helper methods for reading/writing exact byte counts from/to streams

### Data Flow

```
User Input
    ?
Client ? TCP Connection ? Server Event Loop
    ?
ConnectionState (buffers incoming data)
    ?
Tokenizer (lexical analysis)
    ?
Parser (syntax analysis ? AST)
    ?
Executor (evaluates AST & calls Database)
    ?
Database ? ProgressiveHashTable (stores/retrieves data)
    ?
AofWriter (logs operations for persistence)
    ?
Response ? Client
```

### Key Design Patterns

1. **Progressive Rehashing**: Spreads hash table resize operations across multiple requests to maintain consistent latency
2. **Non-Blocking I/O**: Event loop server prevents blocking on slow clients
3. **Intrusive Data Structures**: Hash table nodes directly embed linked-list pointers for efficiency
4. **Append-Only File**: Simple persistence model with easy recovery
5. **Type Inference**: Automatic detection of value types during parsing

## Installation

### Prerequisites

- **.NET 10 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Git** - For cloning the repository
- **PowerShell 7+** (Windows) or **Bash** (Linux/macOS)

### Windows Setup (PowerShell)

1. **Automated Setup**:
   ```powershell
   .\setup.ps1
   ```
   
   This script will:
   - Check for .NET 10 SDK
   - Restore NuGet packages
   - Build the solution in Release mode
   - Verify the build succeeded

2. **Manual Setup** (if script fails):
   ```powershell
   dotnet restore
   dotnet build -c Release
   ```

### Linux/macOS Setup (Bash)

1. **Automated Setup**:
   ```bash
   chmod +x setup.sh
   ./setup.sh
   ```
   
   This script will:
   - Check for .NET 10 SDK
   - Restore NuGet packages
   - Build the solution in Release mode
   - Verify the build succeeded

2. **Manual Setup** (if script fails):
   ```bash
   dotnet restore
   dotnet build -c Release
   ```

## Quick Start

### Using the Automated Startup Scripts

**Windows (PowerShell)**:
```powershell
# Start both server and client in separate windows
.\run.ps1
```

**Linux/macOS (Bash)**:
```bash
chmod +x run.sh
./run.sh
```

### Manual Startup

#### Terminal 1 - Start the Server
```bash
dotnet run --project AdRedis.Server -c Release
```

Expected output:
```
EventLoopServer started on 127.0.0.1:5001.
```

#### Terminal 2 - Start the Client
```bash
dotnet run --project AdRedis.Client -c Release
```

Expected output:
```
Connected to server at 127.0.0.1:5001.
Enter message to send (or 'exit' to quit):
```

## Building the Project

### Full Build
```bash
dotnet build -c Release
```

### Build Specific Project
```bash
dotnet build AdRedis.Server -c Release
dotnet build AdRedis.Client -c Release
```

### Run Tests
```bash
dotnet test
```

## Running the Server

```bash
dotnet run --project AdRedis.Server -c Release
```

The server will:
- Start listening on `127.0.0.1:5001` (localhost)
- Load any previously persisted data from AOF file
- Accept client connections
- Process SET/GET commands
- Persist operations to the AOF file

### Server Configuration

To change the port, edit `AdRedis.Server/Program.cs`:
```csharp
int port = 5001;  // Change this value
```

## Running the Client

```bash
dotnet run --project AdRedis.Client -c Release
```

### Interactive Commands

The client reads commands from stdin. Commands are case-insensitive.

**Single command**:
```
SET mykey myvalue
GET mykey
```

**Multiple commands** (separated by semicolons):
```
SET key1 value1; SET key2 100; GET key1
```

**Exit the client**:
```
exit
```

## Command Examples

### SET Command
Set a key-value pair. Values can be text, numbers, or booleans.

```
SET name Alice
SET count 42
SET active true
```

### GET Command
Retrieve the value for a key.

```
GET name
GET count
GET active
```

### Pipelined Requests
Send multiple commands in one request:

```
SET user:1 John; SET user:2 Jane; GET user:1; GET user:2
```

## Project Structure

```
AdRedis/
??? AdRedis.Server/                    # Server application
?   ??? Program.cs                     # Server entry point
?   ??? EventLoopServer.cs             # Non-blocking event loop server
?   ??? ConnectionState.cs             # Client connection management
?   ??? Parser.cs                      # Lexer & Parser for commands
?   ??? Executor.cs                    # Command execution logic
?   ??? Database.cs                    # Database operations
?
??? AdRedis.Client/                    # Client application
?   ??? Program.cs                     # Client entry point
?   ??? Client.cs                      # TCP client implementation
?
??? AdRedis.DataStructures/            # Core data structures
?   ??? ProgressiveHashTable.cs        # Main hash table with progressive resizing
?   ??? IntrusiveNode.cs               # Hash table node
?   ??? IHashTable.cs                  # Hash table interface
?   ??? Aof/                           # Append-Only File components
?       ??? AofWriter.cs               # Persistence writer
?       ??? AofReader.cs               # Persistence reader
?       ??? AofDefaults.cs             # AOF constants
?       ??? Converters/                # Value type converters
?
??? AdRedis.DataStructures.UnitTests/  # Test suite for data structures
?   ??? ProgressiveHashTableTests.cs
?   ??? FixedSizeHashTableTests.cs
?   ??? Aof/                           # AOF tests
?
??? AdRedis.Util/                      # Shared utilities
?   ??? StreamExtensions.cs            # Stream helpers
?
??? setup.ps1                          # Windows setup script
??? setup.sh                           # Linux/macOS setup script
??? run.ps1                            # Windows run script
??? run.sh                             # Linux/macOS run script
??? README.md                          # This file
```

## Data Persistence

AdRedis uses an Append-Only File (AOF) for persistence:

- **Location**: `%AppData%\AdRedis\data.aof` (Windows) or `~/.config/AdRedis/data.aof` (Linux/macOS)
- **Format**: Plain text log of SET and DEL commands
- **Recovery**: Automatically replayed on server startup

Example AOF file:
```
SET key1 value1
SET key2 100
DEL key1
SET key3 true
```

## Performance Characteristics

- **GET/SET operations**: O(1) average case
- **Hash table resizing**: Progressive (amortized O(1) per operation)
- **Memory efficiency**: Compact representation with intrusive data structures
- **Concurrency**: Non-blocking I/O handles many simultaneous clients

## Development

### Running Tests
```bash
dotnet test
```

### Code Structure Notes
- Uses C# 13 features (records, pattern matching, nullable reference types)
- Targets .NET 10 for latest performance improvements
- Employs functional programming patterns with records and switch expressions

## Contributing

Contributions are welcome! Areas for enhancement:
- Additional commands (DEL, EXISTS, MGET, MSET, etc.)
- Complex data types (lists, sets, hashes)
- Expiration/TTL support
- Replication
- Cluster support

## License

This project is part of the AdRedis repository. Check the repository for license information.

## Troubleshooting

### Port Already in Use
If port 5001 is in use, modify the port in `AdRedis.Server/Program.cs` and `AdRedis.Client/Program.cs`.

### .NET SDK Not Found
Ensure .NET 10 SDK is installed:
```bash
dotnet --version
```

### Build Failures
Clear cache and rebuild:
```bash
dotnet clean
dotnet restore
dotnet build
```

### AOF File Corruption
Delete the AOF file to start fresh:
- Windows: Delete `%AppData%\AdRedis\data.aof`
- Linux/macOS: Delete `~/.config/AdRedis/data.aof`
