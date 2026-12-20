using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace AdNoctem.Substrate.Security;

/// <summary>Removes exact, case-sensitive matches for supplied secrets from a diagnostic message.</summary>
/// <remarks>Does not detect encoded or transformed secrets. The caller retains the original message and secrets.
/// Overlapping matches are masked together. Empty and absent optional secrets are ignored.</remarks>
public static class MessageRedactor
{
    public static string Redact(string message, IEnumerable<SecureString?> secrets)
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));
        if (secrets == null)
            throw new ArgumentNullException(nameof(secrets));

        // Match against the original text so a short secret cannot expose the rest of a longer one.
        bool[]? hidden = null;
        foreach (var secret in secrets)
        {
            if (secret == null || secret.Length == 0)
                continue;

            using var snapshot = secret.Copy();
            var buffer = Marshal.SecureStringToBSTR(snapshot);
            try
            {
                int length = snapshot.Length;
                if (length == 0)
                    continue;

                for (int i = 0; i <= message.Length - length; i++)
                {
                    int j = 0;
                    while (
                        j < length
                        && message[i + j] == (char)Marshal.ReadInt16(buffer, j * sizeof(char))
                    )
                        j++;
                    if (j != length)
                        continue;

                    hidden ??= new bool[message.Length];
                    for (int index = i; index < i + length; index++)
                        hidden[index] = true;
                }
            }
            finally
            {
                Marshal.ZeroFreeBSTR(buffer);
            }
        }

        if (hidden == null)
            return message;

        var result = new StringBuilder();
        for (int i = 0; i < message.Length; i++)
        {
            if (!hidden[i])
                result.Append(message[i]);
            else if (i == 0 || !hidden[i - 1])
                result.Append("<redacted>");
        }
        return result.ToString();
    }
}
