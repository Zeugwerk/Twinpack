using System.Threading;
using System.Threading.Tasks;

namespace Twinpack.Engineering.Processes
{
    /// <summary>
    /// Runs an external program to completion, for example a Beckhoff command line tool.
    /// </summary>
    public interface IProcessRunner
    {
        /// <summary>
        /// Starts <paramref name="request"/> and waits until the program exits.
        /// A non-zero exit code is returned in <see cref="ProcessResult.ExitCode"/>, not thrown.
        /// When <see cref="ProcessRequest.Timeout"/> passes, the program is killed and a
        /// <see cref="System.TimeoutException"/> is thrown. When <paramref name="cancellationToken"/> is cancelled,
        /// the program is killed and an <see cref="System.OperationCanceledException"/> is thrown.
        /// </summary>
        Task<ProcessResult> RunAsync(ProcessRequest request, CancellationToken cancellationToken);
    }
}
