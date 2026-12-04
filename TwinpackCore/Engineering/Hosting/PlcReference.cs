#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>Options of a library reference in a PLC's library manager.</summary>
    [Flags]
    public enum ReferenceOptions
    {
        /// <summary>No options.</summary>
        None = 0,

        /// <summary>The reference is optional.</summary>
        Optional = 1 << 0,

        /// <summary>Hidden when the PLC is referenced as a library itself.</summary>
        HideWhenReferencedAsDependency = 1 << 1,

        /// <summary>The library's symbols are published in the container.</summary>
        PublishSymbolsInContainer = 1 << 2,

        /// <summary>The library's names must be qualified with its namespace.</summary>
        QualifiedOnly = 1 << 3,
    }

    /// <summary>A library reference of a PLC, either a placeholder or a fixed library.</summary>
    public sealed class PlcReference
    {
        /// <summary>A reference.</summary>
        /// <param name="name">The placeholder name, or the library name for a fixed library.</param>
        /// <param name="distributor">The library's distributor (vendor), or <c>null</c> when not known.</param>
        /// <param name="version">
        /// The version the reference resolves to; <c>*</c> or <c>null</c> means the newest installed one. For a
        /// placeholder this is its effective resolution.
        /// </param>
        /// <param name="isPlaceholder">Whether it is a placeholder rather than a fixed library.</param>
        /// <param name="options">The reference's options.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
        public PlcReference(string name, string? distributor, string? version, bool isPlaceholder, ReferenceOptions options)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A reference needs a name.", nameof(name));

            Name = name;
            Distributor = distributor;
            Version = version;
            IsPlaceholder = isPlaceholder;
            Options = options;
        }

        /// <summary>The placeholder name, or the library name for a fixed library.</summary>
        public string Name { get; }

        /// <summary>The library's distributor (vendor), or <c>null</c> when not known.</summary>
        public string? Distributor { get; }

        /// <summary>The version the reference resolves to; <c>*</c> or <c>null</c> means the newest installed one.</summary>
        public string? Version { get; }

        /// <summary>Whether it is a placeholder rather than a fixed library.</summary>
        public bool IsPlaceholder { get; }

        /// <summary>The reference's options.</summary>
        public ReferenceOptions Options { get; }
    }
}
