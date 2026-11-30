using System;

namespace Twinpack.Engineering.Processes
{
    /// <summary>
    /// How a program run by <see cref="IProcessRunner"/> ended.
    /// </summary>
    public sealed class ProcessResult
    {
        /// <summary>A result with the given exit code, output and run time.</summary>
        public ProcessResult(int exitCode, string standardOutput, string standardError, TimeSpan duration)
        {
            ExitCode = exitCode;
            StandardOutput = standardOutput ?? string.Empty;
            StandardError = standardError ?? string.Empty;
            Duration = duration;
        }

        /// <summary>The exit code of the program.</summary>
        public int ExitCode { get; }

        /// <summary>Everything the program wrote to standard output, one line per line.</summary>
        public string StandardOutput { get; }

        /// <summary>Everything the program wrote to standard error, one line per line.</summary>
        public string StandardError { get; }

        /// <summary>How long the program ran.</summary>
        public TimeSpan Duration { get; }

        /// <summary>Whether the program exited with 0.</summary>
        public bool Succeeded => ExitCode == 0;
    }
}
