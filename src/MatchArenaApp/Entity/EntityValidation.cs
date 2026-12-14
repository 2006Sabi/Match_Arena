using System;

namespace MatchArenaApp.Entity;

internal static class EntityValidation
{
    internal static int IdentityId(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "An identity ID cannot be negative.");
        }

        return value;
    }

    internal static long IdentityId(long value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "An identity ID cannot be negative.");
        }

        return value;
    }

    internal static int PositiveId(int value, string parameterName)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "The ID must be greater than zero.");
        }

        return value;
    }

    internal static int Rating(int value, string parameterName)
    {
        if (value < 0 || value > 5000)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "Rating must be between 0 and 5000.");
        }

        return value;
    }

    internal static byte TeamNumber(byte value, string parameterName)
    {
        if (value != 1 && value != 2)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "Team number must be 1 or 2.");
        }

        return value;
    }

    internal static string Username(string? value, string parameterName)
    {
        string username = RequiredText(value, parameterName, 50);

        if (username.Length < 3)
        {
            throw new ArgumentException(
                "Username must contain at least 3 characters.",
                parameterName);
        }

        return username;
    }

    internal static string Region(string? value, string parameterName)
    {
        return RequiredText(value, parameterName, 30);
    }

    internal static string ValidatePlayerStatus(
        string? value,
        string parameterName)
    {
        return OneOf(
            value,
            parameterName,
            "Active",
            "Queued",
            "InMatch",
            "Banned");
    }

    internal static string ValidateQueueStatus(
        string? value,
        string parameterName)
    {
        return OneOf(
            value,
            parameterName,
            "Waiting",
            "Matched",
            "Dequeued",
            "Expired");
    }

    internal static string ValidateMatchStatus(
        string? value,
        string parameterName)
    {
        return OneOf(
            value,
            parameterName,
            "Formed",
            "Completed",
            "Cancelled");
    }

    internal static DateTime Timestamp(
        DateTime value,
        string parameterName)
    {
        if (value == default)
        {
            throw new ArgumentException(
                "Timestamp cannot be the default DateTime value.",
                parameterName);
        }

        return value;
    }

    private static string RequiredText(
        string? value,
        string parameterName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value cannot be empty or whitespace.",
                parameterName);
        }

        string text = value.Trim();

        if (text.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                text,
                $"Value cannot exceed {maximumLength} characters.");
        }

        return text;
    }

    private static string OneOf(
        string? value,
        string parameterName,
        params string[] allowedValues)
    {
        string text = RequiredText(value, parameterName, 20);

        foreach (string allowedValue in allowedValues)
        {
            if (string.Equals(
                text,
                allowedValue,
                StringComparison.OrdinalIgnoreCase))
            {
                return allowedValue;
            }
        }

        throw new ArgumentException(
            $"Value must be one of: {string.Join(", ", allowedValues)}.",
            parameterName);
    }
}