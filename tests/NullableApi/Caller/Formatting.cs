using System;

internal static class Formatting
{
    internal static int Format(AccountId id, NumericId number, Span<char> destination)
    {
        number.TryFormat(destination, out _, default, null);
        return id.ToString(null, null).Length;
    }
}