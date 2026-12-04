#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>
    /// What a host can do. An operation whose capability is missing throws a <see cref="HostException"/> with
    /// <see cref="HostError.NotSupported"/>, and the engine reports the feature as unsupported instead of
    /// working around it.
    /// </summary>
    /// <remarks>
    /// There is no "write the file, then reload the project" fallback for a missing capability: reloading
    /// closes the user's editors and drops their undo history.
    /// </remarks>
    [Flags]
    public enum HostCapabilities : long
    {
        /// <summary>Nothing.</summary>
        None = 0,

        /// <summary><see cref="IEngineeringHost.GetContextAsync"/>.</summary>
        Context = 1L << 0,

        /// <summary>
        /// <see cref="IEngineeringHost.LookupAsync"/>, <see cref="IEngineeringHost.GetChildrenAsync"/> and
        /// <see cref="IEngineeringHost.ProduceXmlAsync"/>.
        /// </summary>
        TreeRead = 1L << 1,

        /// <summary>
        /// Creating, deleting and renaming tree items, and <see cref="IEngineeringHost.ConsumeXmlAsync"/>.
        /// </summary>
        TreeWrite = 1L << 2,

        /// <summary><see cref="IEngineeringHost.GetTextAsync"/>.</summary>
        TextRead = 1L << 3,

        /// <summary><see cref="IEngineeringHost.SetTextAsync"/>.</summary>
        TextWrite = 1L << 4,

        /// <summary>
        /// The host knows which objects are open in an editor, and whether with unsaved changes. Without it,
        /// <see cref="TextSnapshot.Editor"/> is <see cref="EditorState.Unknown"/>.
        /// </summary>
        OpenEditorDetection = 1L << 5,

        /// <summary><see cref="IEngineeringHost.GetReferencesAsync"/>.</summary>
        ReferencesRead = 1L << 6,

        /// <summary>Adding, removing and changing library references.</summary>
        ReferencesWrite = 1L << 7,

        /// <summary>
        /// <see cref="IEngineeringHost.GetProjectVariantAsync"/> and
        /// <see cref="IEngineeringHost.SetProjectVariantAsync"/>.
        /// </summary>
        ProjectVariants = 1L << 8,

        /// <summary><see cref="IEngineeringHost.SetDisabledAsync"/>.</summary>
        EnableDisable = 1L << 9,

        /// <summary><see cref="IEngineeringHost.SaveAllAsync"/>.</summary>
        SaveAll = 1L << 10,

        /// <summary>The host raises <see cref="IEngineeringHost.Changed"/>.</summary>
        Events = 1L << 11,

        /// <summary>Reading and writing graphical languages (FBD, LD, CFC, SFC). No host supports it yet.</summary>
        GraphicalLanguages = 1L << 32,

        /// <summary>Changing part of a text instead of all of it. No host supports it yet.</summary>
        RangeEdits = 1L << 33,

        /// <summary>
        /// Grouping several edits into one undo step of the IDE. No host supports it yet: edits made through
        /// the Automation Interface cannot be undone in the editor at all.
        /// </summary>
        UndoGrouping = 1L << 34,

        /// <summary>Opening an object in an editor at a line. No host supports it yet.</summary>
        OpenAtLine = 1L << 35,

        /// <summary>Writing entries to the IDE's Error List. No host supports it yet.</summary>
        ErrorListWrite = 1L << 36,
    }
}
