using System.Text;

namespace Deckster.Core.Extensions;

public static class StringExtensions
{
    public static string StringJoined<T>(this IEnumerable<T> items, string separator)
    {
        return string.Join(separator, items);
    }
    
    public static string ToCamelCase(this string input)
    {
        if (char.IsLower(input[0]))
        {
            return input;
        }

        var chars = input.ToCharArray();
        chars[0] = char.ToLowerInvariant(chars[0]);
        return new string(chars);
    }
    
    public static string ToPascalCase(this string input)
    {
        if (char.IsUpper(input[0]))
        {
            return input;
        }

        var chars = input.ToCharArray();
        chars[0] = char.ToUpperInvariant(chars[0]);
        return new string(chars);
    }

    public static string ToSnakeCase(this string input)
    {
        if (string.IsNullOrEmpty(input))
            return input ?? string.Empty;

        var span = input.AsSpan();

        var maxLength = span.Length * 2;
        var buffer    = maxLength <= 256 ? stackalloc char[maxLength] : new char[maxLength];

        var  pos = 0;
        var prevLower = false;

        for (var i = 0; i < span.Length; i++)
        {
            var c = span[i];

            if (char.IsUpper(c))
            {
                var nextIsLower = i + 1 < span.Length && char.IsLower(span[i + 1]);
                if (i > 0 && (prevLower || nextIsLower))
                    buffer[pos++] = '_';

                buffer[pos++] = char.ToLowerInvariant(c);
                prevLower     = false;
            }
            else if (c is '-' or ' ' or '.')
            {
                if (pos > 0 && buffer[pos - 1] != '_')
                    buffer[pos++] = '_';
                prevLower = false;
            }
            else
            {
                buffer[pos++] = c;
                prevLower     = char.IsLower(c);
            }
        }

        // Fjern ev. trailing underscore
        if (pos > 0 && buffer[pos - 1] == '_')
            pos--;

        return new string(buffer[..pos]);
    }
    
    public static bool Exists(this string? input)
    {
        return !string.IsNullOrWhiteSpace(input);
    }
}