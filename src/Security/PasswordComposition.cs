using System;
using System.Runtime.InteropServices;
using System.Security;

namespace AdNoctem.Substrate.Security;

/// <summary>Checks caller-selected length and character classes without creating a managed plaintext string.</summary>
/// <remarks>Matches the provisioning preflight's four classes: ASCII lowercase, uppercase, digits, and all other
/// UTF-16 code units. The destination's actual account policy remains authoritative.</remarks>
public static class PasswordComposition
{
    public static bool MeetsRequirements(
        SecureString password,
        int minimumLength,
        int minimumClasses
    )
    {
        if (password == null)
            throw new ArgumentNullException(nameof(password));
        if (minimumLength < 1)
            throw new ArgumentOutOfRangeException(nameof(minimumLength));
        if (minimumClasses < 1 || minimumClasses > 4)
            throw new ArgumentOutOfRangeException(nameof(minimumClasses));

        using var snapshot = password.Copy();
        int length = snapshot.Length;
        if (length < minimumLength)
            return false;

        bool lower = false,
            upper = false,
            digit = false,
            other = false;
        var buffer = Marshal.SecureStringToBSTR(snapshot);
        try
        {
            for (int i = 0; i < length; i++)
            {
                var ch = (char)Marshal.ReadInt16(buffer, i * sizeof(char));
                if (ch >= 'a' && ch <= 'z')
                    lower = true;
                else if (ch >= 'A' && ch <= 'Z')
                    upper = true;
                else if (ch >= '0' && ch <= '9')
                    digit = true;
                else
                    other = true;
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(buffer);
        }

        return (lower ? 1 : 0) + (upper ? 1 : 0) + (digit ? 1 : 0) + (other ? 1 : 0)
            >= minimumClasses;
    }
}
