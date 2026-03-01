namespace AdRedis.DataStructures;

/// <summary>
/// Defines the contract for hash table implementations.
/// </summary>
/// <typeparam name="T">The node type, must implement IIntrusiveHashNode{T} and be a reference type.</typeparam>
internal interface IHashTable<T> where T : class, IIntrusiveHashNode<T>
{
  /// <summary>
  /// Initializes the component and prepares it for use.
  /// </summary>
  void Initialize();

  /// <summary>
  /// Inserts a node into the hash table.
  /// </summary>
  /// <param name="node">The node to insert.</param>
  void Insert(T node);

  /// <summary>
  /// Removes a node from the hash table.
  /// </summary>
  /// <param name="node">The node to remove.</param>
  /// <returns>True if the node was found and removed; otherwise, false.</returns>
  bool Remove(T node);

  /// <summary>
  /// Finds a node in the hash table by hash and predicate.
  /// </summary>
  /// <param name="hash">The hash value of the node being searched for.</param>
  /// <param name="match">A predicate to match the desired node.</param>
  /// <returns>The matching node, or null if not found.</returns>
  T? Find(int hash, Predicate<T> match);

  /// <summary>
  /// Enumerates all nodes in the hash table.
  /// </summary>
  /// <returns>An enumerable of all nodes in the hash table.</returns>
  IEnumerable<T> EnumerateAll();
}
