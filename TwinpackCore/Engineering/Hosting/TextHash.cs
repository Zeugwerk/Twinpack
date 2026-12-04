#nullable enable
using System;
using System.Security.Cryptography;
using System.Text;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>
    /// The hash a host and an engine use to tell whether a text changed between reading and writing it
    /// (compare-and-swap, see <see cref="IEngineeringHost.SetTextAsync"/>).
    /// </summary>
    /// <remarks>
    /// SHA-256 over the UTF-8 bytes of the text with every CR LF replaced by LF, written as 64 lowercase
    /// hexadecimal digits. A <c>null</c> text hashes like an empty one. Line endings are normalized because
    /// the IDE and files on disk do not agree on them.
    /// </remarks>
    public static class TextHash
    {
        /// <summary>The hash of <paramref name="text"/>.</summary>
        public static string Compute(string? text)
        {
            var normalized = (text ?? string.Empty).Replace("\r\n", "\n");
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized));
                var builder = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                    builder.Append(b.ToString("x2"));

                return builder.ToString();
            }
        }

        /// <summary>
        /// Whether <paramref name="text"/> has the hash <paramref name="hash"/> (hexadecimal digits in any case).
        /// </summary>
        public static bool Matches(string? text, string? hash)
        {
            return hash != null && string.Equals(Compute(text), hash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
