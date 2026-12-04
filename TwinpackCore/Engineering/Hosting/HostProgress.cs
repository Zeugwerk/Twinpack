#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>Progress of a long host operation.</summary>
    public sealed class HostProgress
    {
        /// <summary>Progress with a message and, when known, the fraction done.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="fraction"/> is not between 0 and 1.</exception>
        public HostProgress(string? message, double? fraction = null)
        {
            if (fraction.HasValue && (double.IsNaN(fraction.Value) || fraction.Value < 0 || fraction.Value > 1))
                throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "The fraction must be between 0 and 1.");

            Message = message ?? string.Empty;
            Fraction = fraction;
        }

        /// <summary>What the host is doing.</summary>
        public string Message { get; }

        /// <summary>The fraction done, from 0 to 1, or <c>null</c> when it is not known.</summary>
        public double? Fraction { get; }
    }
}
