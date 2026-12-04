#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>
    /// The host port for TwinCAT solutions: how an engine reads and changes what a TwinCAT IDE owns (the PLC
    /// project model, the System Manager tree, documents), without referencing the IDE. The engine decides, the
    /// host applies. Host adapters implement it, for example for TcXaeShell through the Automation Interface, or
    /// headless over files on disk. It follows TwinCAT's object model (tree items, declaration and
    /// implementation, library manager), so it is not meant for other vendors' PLC tools. Its PLC operations
    /// cover TwinCAT 3 PLC projects (<see cref="Twinpack.Engineering.Plc.PlcProjectKind.Classic"/>); its System
    /// Manager operations cover TwinCAT configurations in general.
    /// </summary>
    /// <remarks>
    /// <para><b>Capabilities.</b> A host says what it can do in <see cref="Capabilities"/>. An operation it
    /// cannot do throws a <see cref="HostException"/> with <see cref="HostError.NotSupported"/>.</para>
    /// <para><b>Results and errors.</b> Expected outcomes are return values: <see cref="LookupAsync"/> returns
    /// <c>null</c> for a missing item, and <see cref="SetTextAsync"/> returns a <see cref="TextWriteStatus"/>.
    /// Everything else throws a <see cref="HostException"/>; <see cref="HostException.Error"/> says why, for
    /// example <see cref="HostError.NotFound"/> for a path that does not exist.</para>
    /// <para><b>Threading.</b></para>
    /// <list type="bullet">
    /// <item>Every member may be called from any thread. An implementation that needs a particular thread,
    /// such as the IDE's UI thread, switches to it itself and does not block the caller's thread while it waits.</item>
    /// <item>Callers never block on a returned task (<c>Result</c>, <c>Wait()</c>), above all not on the IDE's
    /// UI thread.</item>
    /// <item>Returned tasks complete, and <see cref="Changed"/> is raised, on a thread other than the IDE's UI
    /// thread.</item>
    /// <item>Cancellation is honoured until the operation reaches the IDE; a call into the IDE that has started
    /// runs to its end.</item>
    /// <item>Operations that can take long (<see cref="SaveAllAsync"/>, <see cref="SetProjectVariantAsync"/>)
    /// report progress and have no timeout. A transport between engine and host must not time them out while
    /// they report progress.</item>
    /// </list>
    /// <para><b>Paths.</b> Tree items are addressed by <see cref="TreePath"/>, which never contains the
    /// localized nested PLC project node.</para>
    /// </remarks>
    public interface ITwinCatHost
    {
        /// <summary>Describes the host.</summary>
        HostInfo Info { get; }

        /// <summary>What the host can do.</summary>
        HostCapabilities Capabilities { get; }

        /// <summary>
        /// Raised when something changes in the host (<see cref="HostCapabilities.Events"/>), never on the IDE's
        /// UI thread. Handlers ignore kinds they do not know.
        /// </summary>
        event EventHandler<HostEvent>? Changed;

        /// <summary>The open solution, its product line, the active PLC, the selection and the active document.</summary>
        Task<HostContext> GetContextAsync(CancellationToken cancellationToken = default);

        /// <summary>The item at <paramref name="path"/>, or <c>null</c> when there is none.</summary>
        Task<TreeItem?> LookupAsync(TreePath path, CancellationToken cancellationToken = default);

        /// <summary>The children of the item at <paramref name="path"/>, in the order the IDE shows them.</summary>
        /// <exception cref="HostException"><see cref="HostError.NotFound"/>: there is no item at <paramref name="path"/>.</exception>
        Task<IReadOnlyList<TreeItem>> GetChildrenAsync(TreePath path, CancellationToken cancellationToken = default);

        /// <summary>Creates the folder <paramref name="name"/> below <paramref name="parent"/> and returns its path.</summary>
        Task<TreePath> CreateFolderAsync(TreePath parent, string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds the object in the file <paramref name="filePath"/> (for example a <c>.TcPOU</c>) below
        /// <paramref name="parent"/> and returns its path. The file must be readable by the host.
        /// </summary>
        Task<TreePath> CreateFromFileAsync(TreePath parent, string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds an object from <paramref name="content"/>, the content of a file named <paramref name="fileName"/>
        /// (for example <c>FB_Axis.TcPOU</c>), below <paramref name="parent"/> and returns its path. Unlike
        /// <see cref="CreateFromFileAsync"/>, engine and host need not share a file system.
        /// </summary>
        Task<TreePath> CreateFromContentAsync(TreePath parent, string fileName, string content, CancellationToken cancellationToken = default);

        /// <summary>Deletes the item at <paramref name="path"/> and everything below it.</summary>
        Task DeleteAsync(TreePath path, CancellationToken cancellationToken = default);

        /// <summary>Renames the item at <paramref name="path"/> and returns its new path.</summary>
        Task<TreePath> RenameAsync(TreePath path, string newName, CancellationToken cancellationToken = default);

        /// <summary>The XML description of the item at <paramref name="path"/>, with its children when <paramref name="recursive"/>.</summary>
        Task<string> ProduceXmlAsync(TreePath path, bool recursive, CancellationToken cancellationToken = default);

        /// <summary>Applies the XML description <paramref name="xml"/> to the item at <paramref name="path"/>.</summary>
        Task ConsumeXmlAsync(TreePath path, string xml, CancellationToken cancellationToken = default);

        /// <summary>
        /// The declaration or implementation of the object at <paramref name="path"/> as the host holds it now,
        /// unsaved editor changes included, with its hash and whether an editor shows it.
        /// </summary>
        /// <exception cref="HostException">
        /// <see cref="HostError.NotSupported"/>: the object has no such text, or its implementation is graphical.
        /// </exception>
        Task<TextSnapshot> GetTextAsync(TreePath path, TextPart part, CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces the declaration or implementation of the object at <paramref name="path"/> with
        /// <paramref name="text"/>, only if its current text still has the hash <paramref name="expectedHash"/>
        /// (<see cref="TextSnapshot.Hash"/>). A concurrent change makes the write return
        /// <see cref="TextWriteStatus.Conflict"/> instead of being lost. While an editor shows the object, the
        /// host writes only as <paramref name="options"/> allow (by default not at all) and otherwise returns
        /// <see cref="TextWriteStatus.EditorOpen"/> or <see cref="TextWriteStatus.EditorOpenUnsaved"/>.
        /// </summary>
        /// <exception cref="HostException">
        /// <see cref="HostError.InvalidArgument"/>: <paramref name="expectedHash"/> is missing.
        /// <see cref="HostError.NotSupported"/>: the object has no such text, or its implementation is graphical.
        /// </exception>
        Task<TextWriteResult> SetTextAsync(TreePath path, TextPart part, string text, string expectedHash, TextWriteOptions? options = null, CancellationToken cancellationToken = default);

        /// <summary>The library references of the PLC <paramref name="plc"/> (<c>TIPC^Plc1</c>).</summary>
        Task<IReadOnlyList<PlcReference>> GetReferencesAsync(TreePath plc, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds <paramref name="reference"/> to the PLC <paramref name="plc"/>. The library must already be
        /// installed; installing libraries is not a host operation.
        /// </summary>
        Task AddReferenceAsync(TreePath plc, PlcReference reference, CancellationToken cancellationToken = default);

        /// <summary>Removes the reference <paramref name="name"/> from the PLC <paramref name="plc"/>.</summary>
        Task RemoveReferenceAsync(TreePath plc, string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// Makes the reference <paramref name="name"/> of the PLC <paramref name="plc"/> resolve to
        /// <paramref name="version"/> (<c>*</c>: the newest installed one). For a placeholder this sets its
        /// effective resolution.
        /// </summary>
        Task SetReferenceVersionAsync(TreePath plc, string name, string version, CancellationToken cancellationToken = default);

        /// <summary>Sets the options of the reference <paramref name="name"/> of the PLC <paramref name="plc"/>.</summary>
        Task SetReferenceOptionsAsync(TreePath plc, string name, ReferenceOptions options, CancellationToken cancellationToken = default);

        /// <summary>
        /// The active variant of the TwinCAT project <paramref name="project"/> (<c>null</c>: the only one), or
        /// <c>null</c> when the project has no variants.
        /// </summary>
        Task<string?> GetProjectVariantAsync(string? project, CancellationToken cancellationToken = default);

        /// <summary>
        /// Switches the TwinCAT project <paramref name="project"/> (<c>null</c>: the only one) to the variant
        /// <paramref name="variant"/>. The IDE reloads the project, which can take long.
        /// </summary>
        Task SetProjectVariantAsync(string? project, string variant, IProgress<HostProgress>? progress = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Disables or enables the item at <paramref name="path"/> (<see cref="HostCapabilities.EnableDisable"/>).
        /// </summary>
        Task SetDisabledAsync(TreePath path, bool disabled, CancellationToken cancellationToken = default);

        /// <summary>Saves every changed document and project of the solution.</summary>
        Task SaveAllAsync(IProgress<HostProgress>? progress = null, CancellationToken cancellationToken = default);
    }
}
