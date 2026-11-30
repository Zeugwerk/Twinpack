using System;
using System.Collections.Generic;
using System.Linq;

namespace Twinpack.Engineering.Processes
{
    /// <summary>
    /// What <see cref="IProcessRunner"/> starts: a program, its arguments and how to run it.
    /// </summary>
    public sealed class ProcessRequest
    {
        /// <summary>
        /// A request to run <paramref name="fileName"/> with <paramref name="arguments"/>.
        /// Pass each argument unquoted as one item; the runner quotes them (see <see cref="CommandLine"/>).
        /// </summary>
        public ProcessRequest(string fileName, IEnumerable<string> arguments = null)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("The program to run is missing.", nameof(fileName));

            FileName = fileName;
            Arguments = (arguments ?? Enumerable.Empty<string>()).ToList().AsReadOnly();
            Environment = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>The program: a full path, or a name the system finds on <c>PATH</c>.</summary>
        public string FileName { get; }

        /// <summary>The arguments, unquoted, one per item.</summary>
        public IReadOnlyList<string> Arguments { get; }

        /// <summary>The working directory of the program; <c>null</c> keeps the current directory.</summary>
        public string WorkingDirectory { get; set; }

        /// <summary>How long the program may run; <c>null</c> waits without a limit.</summary>
        public TimeSpan? Timeout { get; set; }

        /// <summary>
        /// Environment variables for the program. They are added to the inherited environment and replace
        /// variables of the same name.
        /// </summary>
        public IDictionary<string, string> Environment { get; }

        /// <summary>
        /// Called with each line the program writes to standard output, while it runs, for example to log it.
        /// The line is collected in <see cref="ProcessResult.StandardOutput"/> as well.
        /// If the callback throws, <see cref="IProcessRunner.RunAsync"/> throws that exception after the program has exited.
        /// </summary>
        public Action<string> OnStandardOutputLine { get; set; }

        /// <summary>Like <see cref="OnStandardOutputLine"/>, for standard error.</summary>
        public Action<string> OnStandardErrorLine { get; set; }

        /// <summary>The program and its quoted arguments, as one line for logs.</summary>
        public override string ToString()
        {
            return Arguments.Count == 0
                ? CommandLine.Quote(FileName)
                : CommandLine.Quote(FileName) + " " + CommandLine.Join(Arguments);
        }
    }
}
