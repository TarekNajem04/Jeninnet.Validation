//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//

namespace Jeninnet.Validation.Guards.Tests;

[TestClass]
public sealed class GuardTests {
    [TestMethod]
    public void Null_WithNullReference_ThrowsWithCallerParameterName() {
        const string? value = null;
        var act = () => Guard.Against.Null(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("value"));
    }

    [TestMethod]
    public void Null_WithReference_ReturnsTheSameInstance() {
        var value = new object();

        var result = Guard.Against.Null(value);

        MSTestAssertions.That(() => result.Should().Be(value));
    }

    [TestMethod]
    public void Null_WithNullableValue_ReturnsTheUnderlyingValue() {
        int? value = 42;

        var result = Guard.Against.Null(value);

        MSTestAssertions.That(() => result.Should().Be(42));
    }

    [TestMethod]
    public void Null_WithNullNullableValue_Throws() {
        int? value = null;
        var act = () => Guard.Against.Null(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("value"));
    }

    [TestMethod]
    public void NullOrEmpty_WithEmptyString_Throws() {
        var value = string.Empty;
        var act = () => Guard.Against.NullOrEmpty(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("value"));
    }

    [TestMethod]
    public void NullOrEmpty_WithNonEmptyString_ReturnsTheValue() {
        const string value = "order";

        var result = Guard.Against.NullOrEmpty(value);

        MSTestAssertions.That(() => result.Should().Be("order"));
    }

    [TestMethod]
    public void NullOrWhiteSpace_WithWhiteSpace_Throws() {
        const string value = "   ";
        var act = () => Guard.Against.NullOrWhiteSpace(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("value"));
    }

    [TestMethod]
    public void NullOrWhiteSpace_WithText_ReturnsTheValue() {
        const string value = "order";

        var result = Guard.Against.NullOrWhiteSpace(value);

        MSTestAssertions.That(() => result.Should().Be("order"));
    }

    [TestMethod]
    public void NullOrEmpty_WithEmptyCollection_Throws() {
        var value = new List<int>();
        var act = () => Guard.Against.NullOrEmptyCollection(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("value"));
    }

    [TestMethod]
    public void NullOrEmpty_WithPopulatedCollection_ReturnsTheCollection() {
        var value = new List<int> { 1 };

        var result = Guard.Against.NullOrEmptyCollection(value);

        MSTestAssertions.That(() => result.Should().Equal(value));
    }

    [TestMethod]
    public void OutOfRange_WithBoundaryValues_ReturnsTheValue() {
        MSTestAssertions.That(() => Guard.Against.OutOfRange(0, 0, 10).Should().Be(0));
        MSTestAssertions.That(() => Guard.Against.OutOfRange(10, 0, 10).Should().Be(10));
    }

    [TestMethod]
    public void OutOfRange_OutsideTheRange_Throws() {
        const int value = 11;
        var act = () => Guard.Against.OutOfRange(value, 0, 10);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("value"));
    }

    [TestMethod]
    public void Negative_WithNegativeValue_Throws() {
        const int value = -1;
        var act = () => Guard.Against.Negative(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("value"));
    }

    [TestMethod]
    public void Negative_WithZero_ReturnsTheValue() => MSTestAssertions.That(() => Guard.Against.Negative(0).Should().Be(0));

    [TestMethod]
    public void NegativeOrZero_WithZero_Throws() {
        const int value = 0;
        var act = () => Guard.Against.NegativeOrZero(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("value"));
    }

    [TestMethod]
    public void NegativeOrZero_WithPositiveValue_ReturnsTheValue() => MSTestAssertions.That(() => Guard.Against.NegativeOrZero(1).Should().Be(1));

    [TestMethod]
    public void Default_WithDefaultValue_Throws() {
        const int value = 0;
        var act = () => Guard.Against.Default(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("value"));
    }

    [TestMethod]
    public void Default_WithNonDefaultValue_ReturnsTheValue() => MSTestAssertions.That(() => Guard.Against.Default("order").Should().Be("order"));

    [TestMethod]
    public void Empty_WithEmptyGuid_Throws() {
        var value = Guid.Empty;
        var act = () => Guard.Against.Empty(value);

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("value"));
    }

    [TestMethod]
    public void Empty_WithIdentifier_ReturnsTheValue() {
        var value = Guid.NewGuid();

        MSTestAssertions.That(() => Guard.Against.Empty(value).Should().Be(value));
    }

    [TestMethod]
    public void InvalidInput_WithTrueCondition_Throws() {
        const bool isInvalid = true;
        var act = () => Guard.Against.InvalidInput(isInvalid, "The input is invalid.");

        MSTestAssertions.That(() => act.Should().ThrowExactly<ArgumentException>().WithParameterName("isInvalid"));
    }

    [TestMethod]
    public void InvalidInput_WithFalseCondition_DoesNotThrow() {
        var act = () => Guard.Against.InvalidInput(false, "The input is invalid.");

        MSTestAssertions.That(() => act.Should().NotThrow());
    }
}
