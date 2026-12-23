//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
namespace Jeninnet.Validation.Analyzers.Sample.Console.Domain.ValueObjects;

[DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public readonly record struct AgeValueRecordStruct(int Value) : IComparable<AgeValueRecordStruct>, IComparable {
    private readonly string GetDebuggerDisplay() => ToString();

    public bool IsInfant() => Value is >= 0 and < 3;
    public bool IsTeenage() => Value is > 12 and < 19;
    public int CompareTo(AgeValueRecordStruct other) => Value.CompareTo(other.Value);

    int IComparable.CompareTo(object? obj) {
        if(obj is AgeValueRecordStruct other) {
            return CompareTo(other);
        }

        throw new ArgumentException($"Object must be of type {nameof(AgeValueRecordStruct)}.", nameof(obj));
    }

    public static bool operator <(AgeValueRecordStruct left, AgeValueRecordStruct right) => left.CompareTo(right) < 0;

    public static bool operator <=(AgeValueRecordStruct left, AgeValueRecordStruct right) => left.CompareTo(right) <= 0;

    public static bool operator >(AgeValueRecordStruct left, AgeValueRecordStruct right) => left.CompareTo(right) > 0;

    public static bool operator >=(AgeValueRecordStruct left, AgeValueRecordStruct right) => left.CompareTo(right) >= 0;

    public static implicit operator int(AgeValueRecordStruct value) => value.Value;
    public static implicit operator int?(AgeValueRecordStruct value) => value.Value;
    public static implicit operator AgeValueRecordStruct(int value) => new(value);
    public static implicit operator AgeValueRecordStruct(int? value) => new(value ?? -1);
}
