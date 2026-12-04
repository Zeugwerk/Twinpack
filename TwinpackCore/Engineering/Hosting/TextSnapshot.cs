#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>Which text of a PLC object an operation reads or writes.</summary>
    public enum TextPart
    {
        /// <summary>The declaration (the variable part above the code).</summary>
        Declaration = 0,

        /// <summary>The implementation (the code).</summary>
        Implementation = 1,
    }

    /// <summary>Whether an object is open in an editor of the IDE.</summary>
    public enum EditorState
    {
        /// <summary>The host cannot tell, for example because it has no editors.</summary>
        Unknown = 0,

        /// <summary>No editor shows the object.</summary>
        NotOpen = 1,

        /// <summary>An editor shows the object and has no unsaved changes.</summary>
        OpenSaved = 2,

        /// <summary>An editor shows the object and has unsaved changes.</summary>
        OpenUnsaved = 3,
    }

    /// <summary>A text as the host holds it right now, unsaved editor changes included.</summary>
    public sealed class TextSnapshot
    {
        /// <summary>A snapshot of <paramref name="text"/>; the hash is computed with <see cref="TextHash"/>.</summary>
        public TextSnapshot(string? text, EditorState editor)
        {
            Text = text ?? string.Empty;
            Hash = TextHash.Compute(Text);
            Editor = editor;
        }

        /// <summary>The text.</summary>
        public string Text { get; }

        /// <summary>
        /// The hash of <see cref="Text"/> (<see cref="TextHash.Compute"/>). Pass it to
        /// <see cref="IEngineeringHost.SetTextAsync"/> as the expected hash.
        /// </summary>
        public string Hash { get; }

        /// <summary>Whether the object was open in an editor when the text was read.</summary>
        public EditorState Editor { get; }
    }
}
