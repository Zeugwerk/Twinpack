#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>Why a host operation failed.</summary>
    public enum HostError
    {
        /// <summary>The IDE reported an error, for example a COM error; see the inner exception.</summary>
        Failed = 0,

        /// <summary>The tree item, reference or project does not exist.</summary>
        NotFound = 1,

        /// <summary>
        /// The host cannot do this: its <see cref="IEngineeringHost.Capabilities"/> lack it, or the object's
        /// implementation is not text (a graphical language).
        /// </summary>
        NotSupported = 2,

        /// <summary>An argument is invalid, for example a missing expected hash or a name the IDE rejects.</summary>
        InvalidArgument = 3,

        /// <summary>No solution is open.</summary>
        NoSolution = 4,

        /// <summary>The IDE is busy, for example with a modal dialog or a build; trying again later can work.</summary>
        Busy = 5,

        /// <summary>The host is gone, for example because the IDE closed or the connection to it was lost.</summary>
        HostUnavailable = 6,
    }

    /// <summary>A host operation failed. <see cref="Error"/> says why.</summary>
    public class HostException : Exception
    {
        /// <summary>An exception for <paramref name="error"/>.</summary>
        public HostException(HostError error, string message)
            : base(message)
        {
            Error = error;
        }

        /// <summary>An exception for <paramref name="error"/> caused by <paramref name="innerException"/>.</summary>
        public HostException(HostError error, string message, Exception innerException)
            : base(message, innerException)
        {
            Error = error;
        }

        /// <summary>Why the operation failed.</summary>
        public HostError Error { get; }
    }
}
