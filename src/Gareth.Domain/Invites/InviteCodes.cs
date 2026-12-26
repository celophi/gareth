using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Invites;

public static class InviteCodes
{
    public const int Length = 16;

    private const string Alphabet = "abcdefghjklmnpqrstuvwxyz23456789";
    private const int BitsPerCharacter = 5;
    private const int Bits = Length * BitsPerCharacter;
    private const uint CharacterMask = (1U << BitsPerCharacter) - 1;

    private static readonly UInt128 Mask = (UInt128.One << Bits) - 1;
    private static readonly UInt128 Multiplier = new(0x9E37, 0x79B9_7F4A_7C15_F39D);
    private static readonly UInt128 Inverse = new(0x570A, 0x612B_8F91_0C9F_2AB5);

    public static string Of(AccountNumber number)
    {
        var scrambled = Scramble((UInt128)(ulong)number.Value, Multiplier);
        var characters = new char[Length];
        for (var index = Length - 1; index >= 0; index--)
        {
            characters[index] = Alphabet[(int)(uint)(scrambled & CharacterMask)];
            scrambled >>= BitsPerCharacter;
        }

        return new string(characters);
    }

    public static AccountNumber? NumberOf(string? code)
    {
        var text = code?.Trim().ToLowerInvariant() ?? string.Empty;
        if (text.Length != Length)
        {
            return null;
        }

        UInt128 scrambled = 0;
        foreach (var character in text)
        {
            var value = Alphabet.IndexOf(character, StringComparison.Ordinal);
            if (value < 0)
            {
                return null;
            }

            scrambled = (scrambled << BitsPerCharacter) | (uint)value;
        }

        var number = Scramble(scrambled, Inverse);

        return number > 0 && number <= long.MaxValue ? AccountNumber.From((long)number) : null;
    }

    private static UInt128 Scramble(UInt128 value, UInt128 multiplier) => value * multiplier & Mask;
}
