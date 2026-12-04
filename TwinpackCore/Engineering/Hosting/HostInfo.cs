#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>The kind of IDE or environment a host adapter works in.</summary>
    public enum HostKind
    {
        /// <summary>Any other host, for example a test double.</summary>
        Other = 0,

        /// <summary>TcXaeShell (TwinCAT XAE), through the Automation Interface.</summary>
        Xae = 1,

        /// <summary>No IDE: files on disk and Beckhoff's command line tools.</summary>
        File = 2,

        /// <summary>Visual Studio Code or TwinCAT IDE.</summary>
        VsCode = 3,
    }

    /// <summary>Describes a host adapter.</summary>
    public sealed class HostInfo
    {
        /// <summary>A description of a host adapter.</summary>
        public HostInfo(HostKind kind, string? name, string? version)
        {
            Kind = kind;
            Name = name ?? string.Empty;
            Version = version ?? string.Empty;
        }

        /// <summary>The kind of host.</summary>
        public HostKind Kind { get; }

        /// <summary>A name for logs, for example <c>TcXaeShell64</c>.</summary>
        public string Name { get; }

        /// <summary>The version of the IDE or adapter, for logs.</summary>
        public string Version { get; }
    }
}
