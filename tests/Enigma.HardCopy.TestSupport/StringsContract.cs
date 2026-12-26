using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// The contract between a hand-written strings class and its <c>.resx</c>: every property is a key, and a key that is
/// not there throws. Reading them all in a test turns a missing string from a blank label in the running application
/// into a failing build.
/// </summary>
public static class StringsContract
{
    /// <summary>Lists what is wrong with the strings of <paramref name="strings"/>.</summary>
    /// <param name="strings">The strings class.</param>
    /// <returns>One line per problem; empty when every string resolves and every format has a placeholder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="strings"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<string> FindProblems(Type strings)
    {
        ArgumentNullException.ThrowIfNull(strings);

        PropertyInfo[] properties = strings
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(string))
            .ToArray();
        if (properties.Length == 0)
        {
            return [$"{strings.Name} has no string, so nothing was checked."];
        }

        List<string> problems = [];
        foreach (PropertyInfo property in properties)
        {
            string? value;
            try
            {
                value = property.GetValue(null) as string;
            }
            catch (TargetInvocationException ex)
            {
                problems.Add($"{property.Name}: {ex.InnerException?.Message}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                problems.Add($"{property.Name} resolves to nothing.");
            }
            else if (string.Equals(value, property.Name, StringComparison.Ordinal))
            {
                problems.Add($"{property.Name} resolves to its own key.");
            }
            else if (property.Name.EndsWith("Format", StringComparison.Ordinal)
                     && !value.Contains("{0", StringComparison.Ordinal))
            {
                // "{0" rather than "{0}", because an argument may carry a format specifier of its own — "{0:N0}".
                problems.Add($"{property.Name} has no {{0}}: \"{value}\"");
            }
        }

        return problems;
    }
}
