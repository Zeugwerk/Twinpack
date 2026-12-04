#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>What the user is working on, as returned by <see cref="IEngineeringHost.GetContextAsync"/>.</summary>
    public sealed class HostContext
    {
        /// <summary>A context.</summary>
        public HostContext(
            string? solutionPath,
            string? productLine,
            TreePath? activePlc,
            IEnumerable<TreePath?>? selection,
            TreePath? activeDocument)
        {
            SolutionPath = solutionPath;
            ProductLine = productLine;
            ActivePlc = activePlc;
            Selection = (selection ?? Enumerable.Empty<TreePath?>()).Where(p => p != null).Select(p => p!).ToList().AsReadOnly();
            ActiveDocument = activeDocument;
        }

        /// <summary>The full path of the open solution file (<c>*.sln</c>), or <c>null</c> when none is open.</summary>
        public string? SolutionPath { get; }

        /// <summary>The TwinCAT product line of the solution, for example <c>TC3.1.4024</c>, or <c>null</c> when not known.</summary>
        public string? ProductLine { get; }

        /// <summary>The PLC the user works in (<c>TIPC^Plc1</c>), or <c>null</c> when there is none.</summary>
        public TreePath? ActivePlc { get; }

        /// <summary>The tree items selected in the solution tree; empty when nothing (or no tree item) is selected.</summary>
        public IReadOnlyList<TreePath> Selection { get; }

        /// <summary>The tree item shown in the active editor, or <c>null</c>.</summary>
        public TreePath? ActiveDocument { get; }
    }
}
