using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Twinpack.Engineering.Processes
{
    /// <summary>
    /// Builds Windows command lines. .NET Framework and .NET Standard have no
    /// <c>ProcessStartInfo.ArgumentList</c>, so arguments are joined into one string here.
    /// </summary>
    public static class CommandLine
    {
        static readonly char[] CharactersThatNeedQuotes = { ' ', '\t', '\n', '\v', '"' };

        /// <summary>
        /// Quotes one argument so that <c>CommandLineToArgvW</c> and the Microsoft C runtime read it back unchanged:
        /// an argument with spaces, tabs or quotes is put in quotes, quotes inside are escaped with a backslash,
        /// and backslashes are doubled only where they precede a quote. An empty or <c>null</c> argument becomes <c>""</c>.
        /// </summary>
        public static string Quote(string argument)
        {
            if (string.IsNullOrEmpty(argument))
                return "\"\"";

            if (argument.IndexOfAny(CharactersThatNeedQuotes) < 0)
                return argument;

            var sb = new StringBuilder();
            sb.Append('"');
            var backslashes = 0;
            foreach (var c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                }
                else
                {
                    sb.Append('\\', backslashes);
                    sb.Append(c);
                }

                backslashes = 0;
            }

            sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>
        /// Quotes each argument with <see cref="Quote"/> and joins them with spaces. A <c>null</c> list gives an empty string.
        /// </summary>
        public static string Join(IEnumerable<string> arguments)
        {
            return arguments == null ? string.Empty : string.Join(" ", arguments.Select(Quote));
        }
    }
}
