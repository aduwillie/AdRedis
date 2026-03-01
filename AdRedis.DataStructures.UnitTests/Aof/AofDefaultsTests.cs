using AdRedis.DataStructures.Aof;

namespace AdRedis.DataStructures.UnitTests.Aof;

[TestClass]
public class AofDefaultsTests
{
  [TestMethod]
  public void SetCommandOpcode_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x01, AofDefaults.SetCommandOpcode);
  }

  [TestMethod]
  public void DelCommandOpcode_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x02, AofDefaults.DelCommandOpcode);
  }

  [TestMethod]
  public void NullValueType_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x00, AofDefaults.NullValueType);
  }

  [TestMethod]
  public void IntValueType_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x01, AofDefaults.IntValueType);
  }

  [TestMethod]
  public void StringValueType_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x02, AofDefaults.StringValueType);
  }

  [TestMethod]
  public void BoolValueType_HasCorrectValue()
  {
    // Act & Assert
    Assert.AreEqual(0x03, AofDefaults.BoolValueType);
  }

  [TestMethod]
  public void AllOpcodes_AreDistinct()
  {
    // Act
    var opcodes = new[] { AofDefaults.SetCommandOpcode, AofDefaults.DelCommandOpcode };

    // Assert
    Assert.AreEqual(opcodes.Length, opcodes.Distinct().Count());
  }

  [TestMethod]
  public void AllValueTypes_AreDistinct()
  {
    // Act
    var valueTypes = new[]
    {
      AofDefaults.NullValueType,
      AofDefaults.IntValueType,
      AofDefaults.StringValueType,
      AofDefaults.BoolValueType
    };

    // Assert
    Assert.AreEqual(valueTypes.Length, valueTypes.Distinct().Count());
  }
}
