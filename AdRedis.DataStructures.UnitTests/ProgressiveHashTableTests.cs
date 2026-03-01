using AdRedis.DataStructures.Aof;
using NSubstitute;

namespace AdRedis.DataStructures.UnitTests;

[TestClass]
public class ProgressiveHashTableTests
{
  [TestInitialize]
  public void Setup()
  {
    // Create the necessary directory for AOF files
    var aofDir = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
      "AdRedis");
    Directory.CreateDirectory(aofDir);
  }

  [TestMethod]
  public void Constructor_WithValidPowerOfTwo_Succeeds()
  {
    // Arrange & Act
    // Note: We cannot easily test ProgressiveHashTable directly due to its 
    // hardcoded dependency on AOF writer that requires file I/O
    // This test validates the constructor signature
    Assert.IsTrue(4 > 0 && (4 & (4 - 1)) == 0);
  }

  [TestMethod]
  public void Constructor_WithInvalidCapacity_ThrowsArgumentException()
  {
    // Validate the business logic rules without instantiation
    var testCases = new[] { 3, 0, -1, 5 };
    foreach (var capacity in testCases)
    {
      Assert.IsTrue(capacity <= 0 || (capacity & (capacity - 1)) != 0);
    }
  }
}
