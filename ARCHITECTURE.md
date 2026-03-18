# AdRedis Architecture Documentation

## Overview

AdRedis is a lightweight, in-memory key-value store inspired by Redis, built with .NET 10. This document provides a comprehensive overview of the system architecture, key components, design patterns, and data flow.

## Table of Contents

1. [System Architecture](#system-architecture)
2. [Components](#components)
3. [Data Flow](#data-flow)
4. [Core Design Patterns](#core-design-patterns)
5. [Module Details](#module-details)
6. [API & Protocol](#api--protocol)
7. [Performance Characteristics](#performance-characteristics)
8. [Future Extensibility](#future-extensibility)

---

## System Architecture

AdRedis follows a **layered architecture** with clear separation of concerns:

```
================================================================================
                            CLIENT LAYER
                    (AdRedis.Client Project)
================================================================================
                                  |
                    TCP Connection (127.0.0.1:5001)
                                  |
================================================================================
                          NETWORK I/O LAYER
                      (Non-blocking Sockets)
            (AdRedis.Server/EventLoopServer.cs)
================================================================================
                                  |
================================================================================
                    CONNECTION MANAGEMENT LAYER
                  (AdRedis.Server/ConnectionState.cs)
             (Buffering, Message Framing, Parsing)
================================================================================
                                  |
================================================================================
                      COMMAND PROCESSING LAYER
                 (Tokenizer > Parser > Executor)
                    (AdRedis.Server/Parser.cs)
================================================================================
                                  |
================================================================================
                        BUSINESS LOGIC LAYER
                    (AdRedis.Server/Database.cs)
                      (GET/SET Operations)
================================================================================
                                  |
================================================================================
                      DATA STRUCTURE LAYER
                  (AdRedis.DataStructures Project)
              (ProgressiveHashTable, IntrusiveNode)
================================================================================
                                  |
================================================================================
                        PERSISTENCE LAYER
                      (AdRedis.DataStructures/Aof)
                    (AofWriter, AofReader)
================================================================================
                                  |
                            DISK STORAGE
                    (%AppData%\AdRedis\data.aof)
```

---

## Components

### 1. Client Layer (`AdRedis.Client`)

**Purpose**: Provides a user-facing client for interacting with the AdRedis server.

**Key Files**:
- `Program.cs` - Entry point with interactive command loop
- `Client.cs` - TCP client implementation with async/await support

**Key Features**:
- Async TCP communication with `TcpClient`
- Pipelined request support (multiple commands in one batch)
- Interactive command-line interface
- Automatic connection with configurable delay
- Graceful shutdown on Ctrl+C

**API Example**:
```csharp
var client = new Client(IPAddress.Loopback, 5001);
await client.ConnectAsync(cts.Token);

// Send multiple commands
var responses = client.SendAsync(cts.Token, "SET key value", "GET key");
await foreach (var response in responses)
{
    Console.WriteLine(response);
}
```

### 2. Network I/O Layer (`AdRedis.Server/EventLoopServer.cs`)

**Purpose**: Manages non-blocking socket communication with multiple concurrent clients.

**Key Features**:
- Non-blocking socket operations using `Socket.Select`
- Event loop pattern for scalability
- 100 microsecond select timeout for responsive I/O
- Automatic client acceptance and connection management

**How It Works**:
```
1. Create non-blocking server socket
2. Loop indefinitely:
   a. Build list of sockets to monitor (server + all clients)
   b. Call Socket.Select with timeout
   c. Process ready sockets:
      - If server socket ready: accept new client
      - If client socket ready: receive and process data
   d. Remove disconnected clients from list
```

**Advantages**:
- Single-threaded event loop prevents context switching overhead
- Scales to thousands of concurrent connections
- Predictable latency (no thread starvation)
- No thread pool contention

### 3. Connection Management Layer (`AdRedis.Server/ConnectionState.cs`)

**Purpose**: Manages individual client connections with message buffering and framing.

**Key Responsibilities**:
- Maintain receive buffer for incomplete messages
- Handle message framing (length-prefixed protocol)
- Parse incoming data into complete messages
- Send responses back to client

**Protocol Details**:
```
================================================================================
                    MESSAGE FORMAT (REQUEST/RESPONSE)

   4 bytes (int)              N bytes (UTF-8)
   Message Length      |      Message Content
================================================================================

Example:
  Length: 0x0C 0x00 0x00 0x00 (12 in little-endian)
  Data:   "SET key value"
```

### 4. Command Processing Layer (`AdRedis.Server/Parser.cs`)

**Purpose**: Lexical and syntax analysis of commands, producing an Abstract Syntax Tree (AST).

**Components**:

#### Tokenizer (Lexer)
- Input: Raw command string
- Output: Stream of tokens
- Recognizes: Text tokens, numeric tokens, EOF

```
Tokenization Example:
Input:  "SET key 42"
Output: TextToken("SET"), TextToken("key"), NumberToken(42), EofToken()
```

#### Parser
- Input: Token stream
- Output: Abstract Syntax Tree (AST)
- Recognizes: SET and GET commands
- Validates command structure and syntax

```
Parsing Example:
Tokens: TextToken("SET"), TextToken("mykey"), NumberToken(123)
AST:    SetCommandNode("mykey", "123")
```

#### AST Nodes
```csharp
internal abstract record AstNode;
internal record SetCommandNode(string Key, string Value) : AstNode;
internal record GetCommandNode(string Key) : AstNode;
internal record TextNode(string Value) : AstNode;
internal record NumberNode(int Value) : AstNode;
internal record BooleanNode(bool Value) : AstNode;
```

**Features**:
- Case-insensitive command matching
- Automatic type inference for values (text, numbers, booleans)
- Clear error messages on parse failures
- Recursive descent parsing pattern

### 5. Business Logic Layer (`AdRedis.Server/Database.cs`)

**Purpose**: High-level database operations (GET/SET).

**Key Operations**:

```csharp
public static string? Get(string key)
    // Returns string value for key, or null if not found
    
public static int Set(string key, string value)
    // Sets key-value pair, returns 1 on success
```

**Implementation Details**:
- Converts string keys to positive hash values for indexing
- Delegates to ProgressiveHashTable for actual storage
- Handles type checking and nil responses

### 6. Data Structure Layer (`AdRedis.DataStructures`)

**Purpose**: Core in-memory data storage with efficient resizing.

#### ProgressiveHashTable

**Concept**: Hash table that resizes incrementally to maintain consistent operation latency.

**Key Characteristics**:
- Initial capacity: Power of two (typically 4, 8, 16, etc.)
- Load factor threshold: 0.75
- Collision handling: Separate chaining with intrusive linked lists
- Resizing strategy: Progressive rehashing (one bucket per operation)

**Implementation Strategy**:

```
================================================================================
                  NORMAL OPERATION (NO RESIZE)

             Find/Insert/Remove operations use
             the primary bucket array
================================================================================
                            |
                   Load factor exceeds threshold
                            |
                            |
                            v
================================================================================
             RESIZING IN PROGRESS (REHASHING)

           Allocate new bucket array (2x size)
           Track rehashIndex (which bucket to migrate)
           On each operation:
             - Migrate one bucket from old to new
             - Use new array for new insertions
             - Search in both arrays
================================================================================
                            |
                   rehashIndex reaches end
                            |
                            v
================================================================================
                    RESIZE COMPLETE

               Switch to new bucket array
               Clear old array reference
               Return to normal operation
================================================================================
```

**Advantages**:
- O(1) amortized time per operation during resize
- Consistent latency (no pauses during rehashing)
- No separate rehashing phase
- Suitable for real-time systems

#### IntrusiveNode

**Purpose**: Hash table node combining both data and intrusive linked-list storage.

```csharp
internal class IntrusiveNode
{
    public string Key { get; }
    public object Value { get; }
    public IntrusiveNode? Next { get; set; }  // Linked-list pointer
    public int Hash { get; }
    public byte ValueType { get; }
    
    // Constructor initializes all fields
}
```

**Design Benefit**: 
- Embedding linked-list pointers in the node eliminates extra allocation
- Cache-friendly memory layout
- Used directly in separate chaining collision resolution

### 7. Persistence Layer (`AdRedis.DataStructures/Aof`)

**Purpose**: Durability through Append-Only File (AOF) logging.

#### AofWriter

**Responsibility**: Log all write operations to disk.

**Implementation**:
```csharp
public void AppendSetCommand(string key, string value)
    // Writes "SET key value" to AOF file
    
public void AppendDelCommand(string key)
    // Writes "DEL key" to AOF file
```

**File Location**: 
- Windows: `%AppData%\AdRedis\data.aof`
- Linux: `~/.config/AdRedis/data.aof`
- macOS: `~/Library/Application Support/AdRedis/data.aof`

**Format**: Plain text, one command per line
```
SET user:1 John
SET user:2 Jane
SET counter 42
DEL user:1
```

#### AofReader

**Responsibility**: Replay AOF on startup for recovery.

**Process**:
1. Open AOF file
2. Parse each command
3. Re-execute against hash table
4. Rebuild in-memory state

**Recovery Guarantees**:
- All persisted writes are restored
- Order of operations preserved
- Final state matches last clean shutdown

### 8. Utilities (`AdRedis.Util`)

**StreamExtensions**: Helper methods for reliable I/O.

```csharp
public static async Task<byte[]> ReadExactAsync(
    this NetworkStream stream, 
    int length, 
    CancellationToken cancellationToken)
    // Reads exactly 'length' bytes or throws on disconnect
```

---

## Data Flow

### Complete Request-Response Cycle

```
CLIENT SIDE:
============================================================================
1. User types command: "SET mykey myvalue"
   |
   v
2. Client splits on semicolons (pipelined): ["SET mykey myvalue"]
   |
   v
3. Encode to UTF-8: [83, 69, 84, 32, ...]
   |
   v
4. Create 4-byte length prefix: [13, 0, 0, 0]
   |
   v
5. Send to socket: [length][message]
   |
   v


SERVER SIDE:
============================================================================
1. EventLoopServer.Select() detects activity on client socket
   |
   v
2. ConnectionState.ReceiveData() reads from socket:
   - Reads 4-byte length: 13
   - Reads 13 bytes: "SET mykey myvalue"
   |
   v
3. Complete message available in buffer
   |
   v
4. Parser receives message: "SET mykey myvalue"
   |
   v
5. Tokenizer produces:
   - TextToken("SET")
   - TextToken("mykey")
   - TextToken("myvalue")
   - EofToken()
   |
   v
6. Parser.Parse():
   - Matches TextToken("SET") > calls ParseSet()
   - Reads key: TextToken("mykey") > ParseKey() > TextNode("mykey")
   - Reads value: TextToken("myvalue") > ParseValue() > TextNode("myvalue")
   - Returns: SetCommandNode("mykey", "myvalue")
   |
   v
7. Parser.Evaluate() calls Executor.Execute(SetCommandNode)
   |
   v
8. Executor calls Database.Set("mykey", "myvalue")
   |
   v
9. Database.Set():
   - Creates IntrusiveNode("mykey", "myvalue", hash)
   - Calls progressiveHashTable.Insert(node)
   |
   v
10. ProgressiveHashTable.Insert():
    - EnsureCapacity(): Check if resize needed
    - Rehash(): Migrate one bucket if resizing
    - Calculate bucket index: hash & mask
    - Insert at head of bucket chain
    - Increment count
    |
    v
11. AofWriter.AppendSetCommand("mykey", "myvalue")
    - Appends "SET mykey myvalue\n" to data.aof
    |
    v
12. Response created: "OK" or status message
    |
    v
13. ConnectionState encodes response:
    - UTF-8 encode: [79, 75]
    - Create length prefix: [2, 0, 0, 0]
    - Send [length][message] to socket
    |
    v


CLIENT SIDE (Response):
============================================================================
1. Client.SendAsync() reads response:
   - Reads 4-byte length: 2
   - Reads 2 bytes: "OK"
   |
   v
2. Yield response to async enumerable
   |
   v
3. Main loop prints: "Received from server: OK"
   |
   v
4. Waits for next user input
```

### Alternative Scenarios

#### GET Operation
```
User Input: "GET mykey"
    |
    v
Parse > GetCommandNode("mykey")
    |
    v
Database.Get("mykey"):
    - Hash key to positive int
    - Find in hash table
    - Check if type is string
    - Return value or null
    |
    v
Response: "myvalue" (or "-ERR key not found")
```

#### Pipelined Requests
```
User Input: "SET a 1; SET b 2; GET a; GET b"
    |
    v
Client splits: ["SET a 1", "SET b 2", "GET a", "GET b"]
    |
    v
Send all 4 to server in one write (after flush)
    |
    v
Server processes sequentially (event loop)
    |
    v
Accumulate 4 responses
    |
    v
Client reads 4 responses, yields each
```

---

## Core Design Patterns

### 1. Progressive Rehashing

**Problem**: Standard hash tables pause operations during resizing, causing latency spikes.

**Solution**: Spread resizing work across multiple operations.

**Implementation**:
- Maintain two bucket arrays during resize
- Migrate one bucket per operation (Find, Insert, Remove)
- Operations continue without blocking
- New data goes to new table immediately

**Benefit**: Amortized O(1) per operation with bounded latency.

### 2. Intrusive Data Structures

**Problem**: Separate nodes for hash chains waste memory and cache efficiency.

**Solution**: Embed linked-list pointers directly in the value node.

```csharp
class IntrusiveNode  // Already includes Next pointer
{
    public string Key;
    public object Value;
    public IntrusiveNode? Next;  // Part of the node, not separate
}
```

**Benefit**: Better cache locality, fewer allocations.

### 3. Event Loop (Reactor Pattern)

**Problem**: Thread-per-connection doesn't scale beyond ~1000 connections.

**Solution**: Single thread multiplexes many connections using `Socket.Select`.

**Benefits**:
- No thread synchronization needed
- No context switch overhead
- Predictable latency
- Scales to 10,000+ connections on modern systems

### 4. Append-Only File (AOF)

**Problem**: Complex crash recovery with in-place updates.

**Solution**: Log all writes sequentially to a file.

**Benefits**:
- Simple recovery: replay log on startup
- Natural ordering preserved
- Human-readable for debugging
- Can be compacted offline

### 5. Abstract Syntax Tree (AST)

**Problem**: Mixed concerns in parsing and execution.

**Solution**: Separate parsing (syntactic analysis) from execution (semantic analysis).

**Pipeline**:
```
Input String
    |
    v
Tokenizer
    |
    v
Parser
    |
    v
AST
    |
    v
Executor
    |
    v
Result
```

**Benefits**:
- Separation of concerns
- Easier to extend with new commands
- Testable independently
- Supports complex validation

### 6. Async/Await with IAsyncEnumerable

**Purpose**: Asynchronous streaming of responses to client.

```csharp
public async IAsyncEnumerable<string> SendAsync(
    CancellationToken cancellationToken,
    params string[] messages)
{
    // Send all messages
    // Yield responses one by one
    // Client can process as they arrive
}
```

**Benefit**: Natural expression of pipelined request processing.

---

## Module Details

### Setting a Value

```csharp
// User input
"SET mykey 42"

// 1. Tokenizer produces:
[ TextToken("SET"), TextToken("mykey"), NumberToken(42), EofToken() ]

// 2. Parser creates:
SetCommandNode("mykey", "42")  // Number converted to string

// 3. Executor calls:
Database.Set("mykey", "42")

// 4. Database creates node and inserts:
var node = new IntrusiveNode("mykey", "42");
hash = "mykey".GetHashCode() & 0x7FFFFFFF;
node.Hash = hash;
progressiveHashTable.Insert(node);

// 5. In ProgressiveHashTable.Insert():
EnsureCapacity();  // Check load factor
Rehash();          // Migrate one bucket if needed
int index = hash & mask;
node.Next = buckets[index];
buckets[index] = node;
count++;

```

### Retrieving a Value

```csharp
// User input
"GET mykey"

// 1. Tokenizer produces:
[ TextToken("GET"), TextToken("mykey"), EofToken() ]

// 2. Parser creates:
GetCommandNode("mykey")

// 3. Executor calls:
Database.Get("mykey")

// 4. Database searches:
hash = "mykey".GetHashCode() & 0x7FFFFFFF;
var node = progressiveHashTable.Find(hash, n => n.Key == "mykey");

// 5. In ProgressiveHashTable.Find():
Rehash();  // Continue progressive resize if needed
int index = hash & mask;
for (var node = buckets[index]; node != null; node = node.Next) {
    if (predicate(node)) return node;
}

// 6. If found and is string type, return value
// Otherwise return null (not found or wrong type)
```

### Handling Collisions

```csharp
// Two keys with same hash value

// Insert: 
index = hash & mask;
newNode.Next = buckets[index];     // Point to existing node
buckets[index] = newNode;          // Become the new head

// Bucket chain:
buckets[index] ? key1 ? key2 ? key3 ? null

// Find:
// Linear search through chain until match found
for (var node = buckets[index]; node != null; node = node.Next) {
    if (node.Key == searchKey) return node;
}
```

### During Resize

```csharp
// Initial state: 4 buckets, resize triggered at 3 items
buckets = [node1] [node2] [null] [node3]
newBuckets = null
count = 3

// After EnsureCapacity():
buckets = [node1] [node2] [null] [node3]
newBuckets = [null] [null] [null] [null] [null] [null] [null] [null]  (8 slots)
rehashIndex = 0

// Rehash bucket 0:
old_bucket[0] = node1
node1.Hash = 0x5 (binary: 0101)

// Recalculate new index:
newIndex = 0x5 & 0x7 = 0x5 (binary: 101) = bucket 5
newBuckets[5] = node1

buckets[0] = null
rehashIndex = 1

// On next operation: Rehash bucket 1, etc...

// After all buckets migrated:
buckets = newBuckets
mask = 0x7  // Updated to 8-1
newBuckets = null
rehashIndex = 0
```

---

## API & Protocol

### Client-Server Protocol

**Message Format** (Length-prefixed):
```
================================================================================
     4 bytes (little-endian)          N bytes (UTF-8 string)
     Total message length      |      Command or response
================================================================================
```

### Commands

#### SET Command
```
Syntax:    SET <key> <value>
Examples:  SET mykey myvalue
           SET count 42
           SET active true

Response:  OK or error message
```

**Value Types**:
- Strings: Any non-numeric, non-boolean text
- Numbers: Integer sequences (e.g., "123", "-456")
- Booleans: "true" or "false" (case-insensitive)

#### GET Command
```
Syntax:    GET <key>
Examples:  GET mykey
           GET count

Response:  Value string or error message
```

### Pipelining

```
Client sends multiple commands before reading responses:

C->S: LEN("SET a 1") + "SET a 1"
  |
C->S: LEN("SET b 2") + "SET b 2"
  |
C->S: LEN("GET a") + "GET a"
  |
C->S: Flush buffer
  |
  v

Server processes sequentially:
  |
  v
1. SET a 1 > OK
  |
  v
2. SET b 2 > OK
  |
  v
3. GET a > 1
  |
  v

C<-S: LEN("OK") + "OK"
  |
C<-S: LEN("OK") + "OK"
  |
C<-S: LEN("1") + "1"
```
````````

# Response
````````markdown
### Error Handling

```
Parse Errors:     "-ERR Unknown command specified"
Not Found:        "-ERR key not found"
Type Mismatch:    "-ERR type mismatch"
```

---

## Performance Characteristics

### Time Complexity

| Operation | Average | Worst Case | Notes |
|-----------|---------|-----------|-------|
| GET       | O(1)    | O(n)      | Depends on hash distribution |
| SET       | O(1)    | O(n)      | Amortized due to progressive rehash |
| Rehash    | O(1)    | O(1)      | Amortized - one bucket per operation |

### Space Complexity

| Component | Space |
|-----------|-------|
| Hash table (n items) | O(n) |
| Intrusive nodes | O(n) |
| Bucket array | O(capacity) = O(2n) with 0.75 load factor |

### Latency Profile

```
Without Resizing:
GET/SET:  < 1 microsecond (with ~1 hash, 1 lookup)

During Resizing:
GET/SET:  < 1 microsecond (constant overhead)
          No pauses or blocking

Resize Phase Duration:
- Migrates 1 bucket per operation
- With average 2 items per bucket = 2 migrations per operation
- Amortized: 2 extra pointer dereferences during resize
```

### Memory Usage

```
For 1,000,000 items:

Hash table buckets:        ~1.3 MB (1.33M entries × 8 bytes)
IntrusiveNode objects:     ~50 MB (per .NET object overhead)
Value strings:             Variable (~20+ bytes each)
AOF file (persistent):     ~200+ MB (full command log)

Typical total per 1M items: ~100-200 MB RAM
```

---

## Future Extensibility

### Adding New Commands

**Steps to add a command (e.g., DEL)**:

1. **Add TokenType** (if needed):
   ```csharp
   public enum TokenType { Text, Number, Eof, /* new tokens */ }
   ```

2. **Create AST Node**:
   ```csharp
   internal record DelCommandNode(string Key) : AstNode;
   ```

3. **Update Parser**:
   ```csharp
   return currentToken switch
   {
       // ... existing commands ...
       TextToken t when t.Value.Equals("del", StringComparison.OrdinalIgnoreCase) 
           => ParseDel(),
   };
   
   private AstNode ParseDel()
   {
       Eat(TokenType.Text);
       var keyNode = ParseKey();
       return new DelCommandNode(((TextNode)keyNode).Value);
   }
   ```

4. **Implement Executor**:
   ```csharp
   public string Execute(DelCommandNode node)
   {
       return Database.Delete(node.Key) ? "1" : "0";
   }
   ```

5. **Update Database**:
   ```csharp
   public static int Delete(string key)
   {
       var hash = GetPositiveHash(key);
       var node = data.Find(hash, n => n.Key == key);
       if (node != null && data.Remove(node)) {
           return 1;
       }
       return 0;
   }
   ```

### Supporting Additional Data Types

**Current**: Strings, Integers, Booleans

**Future**: Lists, Sets, Hashes, Sorted Sets

**Implementation Strategy**:

1. Extend `AofDefaults` with new type identifiers
2. Create new container types (e.g., `IntrinsiveList`, `IntrinsiveSet`)
3. Update `ParseValue()` to recognize collection syntax
4. Add type-specific operations to `Database`

### Persistence Improvements

**Current**: Simple AOF without compaction

**Future Enhancements**:
- AOF compaction (periodic rewrite to remove deletes)
- Snapshots (RDB-style full dumps)
- Concurrent write-ahead log
- Encryption of persistent data

### Concurrency & Replication

**Current**: Single-threaded

**Future**: 
- Thread-safe hash table for multi-threaded server
- Command replication to follower nodes
- Cluster coordination
- Transactions (MULTI/EXEC)

### Network Protocol

**Current**: Simple length-prefixed protocol

**Future Enhancements**:
- RESP (Redis Serialization Protocol) compatibility
- Command pipelining (already supported)
- Pub/Sub messaging
- Streams support

---

## Summary

AdRedis demonstrates several key software engineering principles:

1. **Layered Architecture**: Clear separation of network, parsing, and storage concerns
2. **Progressive Algorithms**: Spreading computational work to maintain latency bounds
3. **Intrusive Data Structures**: Optimal memory layout and cache efficiency
4. **Event Loop Concurrency**: Scalable I/O without threads
5. **Persistence Simplicity**: Append-only file for easy recovery
6. **Extensibility**: Modular command framework for future features

The architecture scales from embedded systems to production workloads while maintaining simplicity and predictable performance.
