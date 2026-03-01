using AdRedis.DataStructures.Aof;
using AdRedis.DataStructures.Converters;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace AdRedis.DataStructures.UnitTests.Aof;

[TestClass]
public class AofValueConvertersTests
{
  [TestMethod]
  public void ConvertFromInt_ValidValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = 42;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(value);

    // Assert
    Assert.AreEqual(5, bytes.Length);
    Assert.AreEqual(AofDefaults.IntValueType, bytes[0]);
    var convertedBack = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertToInt_ValidBytes_ReturnsCorrectValue()
  {
    // Arrange
    var originalValue = 42;
    var bytes = AofValueConverters.ConvertFromInt(originalValue);

    // Act
    var convertedValue = AofValueConverters.ConvertToInt(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(originalValue, convertedValue);
  }

  [TestMethod]
  public void ConvertFromInt_ZeroValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = 0;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(value);

    // Assert
    Assert.AreEqual(5, bytes.Length);
    Assert.AreEqual(AofDefaults.IntValueType, bytes[0]);
  }

  [TestMethod]
  public void ConvertFromInt_NegativeValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = -42;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(value);

    // Assert
    Assert.AreEqual(5, bytes.Length);
    Assert.AreEqual(AofDefaults.IntValueType, bytes[0]);
    var convertedBack = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromInt_MaxValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = int.MaxValue;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(value);

    // Assert
    var convertedBack = AofValueConverters.ConvertToInt(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromInt_MinValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = int.MinValue;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(value);

    // Assert
    var convertedBack = AofValueConverters.ConvertToInt(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromString_ValidValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = "test-value";

    // Act
    var bytes = AofValueConverters.ConvertFromString(value);

    // Assert
    Assert.AreEqual(AofDefaults.StringValueType, bytes[0]);
    var convertedBack = Encoding.UTF8.GetString(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertToString_ValidBytes_ReturnsCorrectValue()
  {
    // Arrange
    var originalValue = "test-value";
    var bytes = AofValueConverters.ConvertFromString(originalValue);

    // Act
    var convertedValue = AofValueConverters.ConvertToString(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(originalValue, convertedValue);
  }

  [TestMethod]
  public void ConvertFromString_EmptyString_ReturnsCorrectBytes()
  {
    // Arrange
    var value = "";

    // Act
    var bytes = AofValueConverters.ConvertFromString(value);

    // Assert
    Assert.AreEqual(1, bytes.Length);
    Assert.AreEqual(AofDefaults.StringValueType, bytes[0]);
  }

  [TestMethod]
  public void ConvertFromString_UnicodeCharacters_ReturnsCorrectBytes()
  {
    // Arrange
    var value = "?????"; // Hello in Japanese

    // Act
    var bytes = AofValueConverters.ConvertFromString(value);

    // Assert
    Assert.AreEqual(AofDefaults.StringValueType, bytes[0]);
    var convertedBack = Encoding.UTF8.GetString(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromString_LongString_ReturnsCorrectBytes()
  {
    // Arrange
    var value = new string('x', 10000);

    // Act
    var bytes = AofValueConverters.ConvertFromString(value);

    // Assert
    var convertedBack = AofValueConverters.ConvertToString(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromBool_TrueValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = true;

    // Act
    var bytes = AofValueConverters.ConvertFromBool(value);

    // Assert
    Assert.AreEqual(2, bytes.Length);
    Assert.AreEqual(AofDefaults.BoolValueType, bytes[0]);
    Assert.AreEqual(1, bytes[1]);
  }

  [TestMethod]
  public void ConvertFromBool_FalseValue_ReturnsCorrectBytes()
  {
    // Arrange
    var value = false;

    // Act
    var bytes = AofValueConverters.ConvertFromBool(value);

    // Assert
    Assert.AreEqual(2, bytes.Length);
    Assert.AreEqual(AofDefaults.BoolValueType, bytes[0]);
    Assert.AreEqual(0, bytes[1]);
  }

  [TestMethod]
  public void ConvertToBool_TrueBytes_ReturnsTrue()
  {
    // Arrange
    var bytes = AofValueConverters.ConvertFromBool(true);

    // Act
    var convertedValue = AofValueConverters.ConvertToBool(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(true, convertedValue);
  }

  [TestMethod]
  public void ConvertToBool_FalseBytes_ReturnsFalse()
  {
    // Arrange
    var bytes = AofValueConverters.ConvertFromBool(false);

    // Act
    var convertedValue = AofValueConverters.ConvertToBool(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(false, convertedValue);
  }

  [TestMethod]
  public void RoundTrip_Int_PreservesValue()
  {
    // Arrange
    var originalValue = 12345;

    // Act
    var bytes = AofValueConverters.ConvertFromInt(originalValue);
    var roundTripValue = AofValueConverters.ConvertToInt(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(originalValue, roundTripValue);
  }

  [TestMethod]
  public void RoundTrip_String_PreservesValue()
  {
    // Arrange
    var originalValue = "test-string-12345";

    // Act
    var bytes = AofValueConverters.ConvertFromString(originalValue);
    var roundTripValue = AofValueConverters.ConvertToString(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(originalValue, roundTripValue);
  }

  [TestMethod]
  public void RoundTrip_Bool_PreservesValue()
  {
    // Arrange
    var originalValue = true;

    // Act
    var bytes = AofValueConverters.ConvertFromBool(originalValue);
    var roundTripValue = AofValueConverters.ConvertToBool(bytes.AsSpan(1));

    // Assert
    Assert.AreEqual(originalValue, roundTripValue);
  }

  [TestMethod]
  public void ConvertFromString_SpecialCharacters_ReturnsCorrectBytes()
  {
    // Arrange
    var value = "test\r\nvalue\t!@#$%^&*()";

    // Act
    var bytes = AofValueConverters.ConvertFromString(value);

    // Assert
    var convertedBack = AofValueConverters.ConvertToString(bytes.AsSpan(1));
    Assert.AreEqual(value, convertedBack);
  }

  [TestMethod]
  public void ConvertFromInt_AllIntegers_RoundTrips()
  {
    // Arrange
    var testValues = new[] { 0, 1, -1, 100, -100, int.MaxValue, int.MinValue };

    // Act & Assert
    foreach (var value in testValues)
    {
      var bytes = AofValueConverters.ConvertFromInt(value);
      var roundTrip = AofValueConverters.ConvertToInt(bytes.AsSpan(1));
      Assert.AreEqual(value, roundTrip, $"Failed for value: {value}");
    }
  }
}
