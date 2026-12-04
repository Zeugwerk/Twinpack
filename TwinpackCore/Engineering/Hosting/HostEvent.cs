#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>
    /// What changed in the host. Later versions can add kinds; a consumer ignores kinds it does not know.
    /// </summary>
    public enum HostEventKind
    {
        /// <summary>A kind this version does not know.</summary>
        Unknown = 0,

        /// <summary>A solution was opened; <see cref="HostEvent.Path"/> is the solution file.</summary>
        SolutionOpened = 1,

        /// <summary>The solution was closed; <see cref="HostEvent.Path"/> is the solution file.</summary>
        SolutionClosed = 2,

        /// <summary>A project was loaded; <see cref="HostEvent.Path"/> is the project file.</summary>
        ProjectLoaded = 3,

        /// <summary>A project was unloaded; <see cref="HostEvent.Path"/> is the project file.</summary>
        ProjectUnloaded = 4,

        /// <summary>The user switched to another PLC; <see cref="HostEvent.Plc"/> is the new one, or <c>null</c>.</summary>
        ActivePlcChanged = 5,

        /// <summary>The IDE's colour theme changed.</summary>
        ThemeChanged = 6,

        /// <summary>A file was saved; <see cref="HostEvent.Path"/> is the file.</summary>
        FileSaved = 7,
    }

    /// <summary>A change in the host, raised by <see cref="IEngineeringHost.Changed"/>.</summary>
    public sealed class HostEvent : EventArgs
    {
        /// <summary>An event.</summary>
        public HostEvent(HostEventKind kind, string? path = null, TreePath? plc = null)
        {
            Kind = kind;
            Path = path;
            Plc = plc;
        }

        /// <summary>What changed.</summary>
        public HostEventKind Kind { get; }

        /// <summary>The file the change is about (solution, project or saved file), or <c>null</c>.</summary>
        public string? Path { get; }

        /// <summary>The PLC the change is about, or <c>null</c>.</summary>
        public TreePath? Plc { get; }
    }
}
