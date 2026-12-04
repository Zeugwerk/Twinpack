#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>What a text write does when the object is open in an editor.</summary>
    /// <remarks>
    /// Writing a declaration or implementation into an object whose editor is open clears the editor's undo
    /// history, moves the caret and writes the whole object to disk at once, unsaved changes of the user
    /// included. So a host refuses by default, and the engine decides, for example after asking the user.
    /// </remarks>
    public enum OpenEditorPolicy
    {
        /// <summary>Do not write while an editor shows the object.</summary>
        Refuse = 0,

        /// <summary>Write when the editor has no unsaved changes; refuse when it has.</summary>
        WriteIfSaved = 1,

        /// <summary>Write even when the editor has unsaved changes; they are saved to disk with the write.</summary>
        Write = 2,
    }

    /// <summary>Options of a text write.</summary>
    public sealed class TextWriteOptions
    {
        /// <summary>New options that refuse to write into an object that is open in an editor.</summary>
        public static TextWriteOptions Default => new TextWriteOptions();

        /// <summary>What to do when the object is open in an editor. Default: <see cref="OpenEditorPolicy.Refuse"/>.</summary>
        public OpenEditorPolicy WhenOpen { get; set; } = OpenEditorPolicy.Refuse;
    }

    /// <summary>How a text write ended.</summary>
    public enum TextWriteStatus
    {
        /// <summary>The text was written.</summary>
        Written = 0,

        /// <summary>Nothing was written: the text changed since it was read (the expected hash differs).</summary>
        Conflict = 1,

        /// <summary>Nothing was written: an editor shows the object and the options did not allow writing.</summary>
        EditorOpen = 2,

        /// <summary>
        /// Nothing was written: an editor shows the object with unsaved changes, and the options did not allow
        /// writing.
        /// </summary>
        EditorOpenUnsaved = 3,
    }

    /// <summary>The result of <see cref="IEngineeringHost.SetTextAsync"/>.</summary>
    public sealed class TextWriteResult
    {
        /// <summary>A result with <paramref name="status"/> and the hash of the text the host now holds.</summary>
        public TextWriteResult(TextWriteStatus status, string? hash)
        {
            Status = status;
            Hash = hash ?? string.Empty;
        }

        /// <summary>How the write ended.</summary>
        public TextWriteStatus Status { get; }

        /// <summary>
        /// The hash of the text the host holds after the call: the new text when it was written, otherwise the
        /// current text, so a caller can tell whether it has to read again.
        /// </summary>
        public string Hash { get; }

        /// <summary>Whether the text was written.</summary>
        public bool Succeeded => Status == TextWriteStatus.Written;
    }
}
