using System;
using System.Security;
using Xunit;

namespace AdNoctem.Substrate.Security.Tests;

public sealed class MessageRedactorTests
{
    [Theory]
    [InlineData("abcde abc abcde", "abc", "cde", "<redacted> <redacted> <redacted>")]
    [InlineData("abcde", "abc", "abcde", "<redacted>")]
    [InlineData("ABC abc", "abc", "", "ABC <redacted>")]
    [InlineData("a\0b-x*y", "a\0b", "x*y", "<redacted>-<redacted>")]
    [InlineData("unchanged", "missing", "", "unchanged")]
    public void MasksEveryOccurrenceInEitherOrder(
        string message,
        string first,
        string second,
        string expected
    )
    {
        using var a = Secure(first);
        using var b = Secure(second);
        Assert.Equal(expected, MessageRedactor.Redact(message, new SecureString?[] { a, null, b }));
        Assert.Equal(expected, MessageRedactor.Redact(message, new[] { b, a }));
        Assert.Equal(first.Length, a.Length);
    }

    [Fact]
    public void UnreadableSecretCannotReturnAnUnredactedMessage()
    {
        var secret = Secure("abc");
        secret.Dispose();
        Assert.Throws<ObjectDisposedException>(() =>
            MessageRedactor.Redact("abc", new[] { secret })
        );
    }

    private static SecureString Secure(string text)
    {
        var secret = new SecureString();
        foreach (var character in text)
            secret.AppendChar(character);
        secret.MakeReadOnly();
        return secret;
    }
}
