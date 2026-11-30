using System;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Twinpack.Engineering.Processes
{
    /// <summary>
    /// <see cref="IProcessRunner"/> on <see cref="Process"/>: starts the program without a window, reads standard
    /// output and standard error as UTF-8 while it runs, and kills it on timeout or cancellation.
    /// Only the program itself is killed, not processes it started.
    /// </summary>
    public sealed class ProcessRunner : IProcessRunner
    {
        static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

        /// <summary>A shared instance; the runner keeps no state between runs.</summary>
        public static ProcessRunner Default { get; } = new ProcessRunner();

        /// <inheritdoc/>
        public Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            cancellationToken.ThrowIfCancellationRequested();
            return Task.Run(() => Run(request, cancellationToken));
        }

        static ProcessResult Run(ProcessRequest request, CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = request.FileName,
                Arguments = CommandLine.Join(request.Arguments),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            if (!string.IsNullOrEmpty(request.WorkingDirectory))
                startInfo.WorkingDirectory = request.WorkingDirectory;

            foreach (var variable in request.Environment)
                startInfo.Environment[variable.Key] = variable.Value;

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();
            ExceptionDispatchInfo callbackFailure = null;

            void Collect(string line, StringBuilder sink, Action<string> callback)
            {
                if (line == null)
                    return;

                lock (sink)
                    sink.AppendLine(line);

                if (callback == null)
                    return;

                try
                {
                    callback(line);
                }
                catch (Exception ex)
                {
                    Interlocked.CompareExchange(ref callbackFailure, ExceptionDispatchInfo.Capture(ex), null);
                }
            }

            var stopwatch = Stopwatch.StartNew();
            using (var process = new Process { StartInfo = startInfo })
            {
                process.OutputDataReceived += (s, e) => Collect(e.Data, stdout, request.OnStandardOutputLine);
                process.ErrorDataReceived += (s, e) => Collect(e.Data, stderr, request.OnStandardErrorLine);

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                while (!process.WaitForExit((int)PollInterval.TotalMilliseconds))
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        Kill(process);
                        throw new OperationCanceledException($"{request.FileName} was cancelled.", cancellationToken);
                    }

                    if (request.Timeout.HasValue && stopwatch.Elapsed > request.Timeout.Value)
                    {
                        Kill(process);
                        throw new TimeoutException($"{request.FileName} did not finish within {request.Timeout.Value}.");
                    }
                }

                // WaitForExit() without a timeout also waits until the redirected output has been read to the end.
                process.WaitForExit();
                stopwatch.Stop();

                callbackFailure?.Throw();

                string output, error;
                lock (stdout)
                    output = stdout.ToString();
                lock (stderr)
                    error = stderr.ToString();

                return new ProcessResult(process.ExitCode, output, error, stopwatch.Elapsed);
            }
        }

        static void Kill(Process process)
        {
            try
            {
                process.Kill();
                // With a timeout: a child of the program may still hold the output pipes open.
                process.WaitForExit(5000);
            }
            catch (InvalidOperationException)
            {
                // already exited
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // exiting, or not ours to kill
            }
        }
    }
}
