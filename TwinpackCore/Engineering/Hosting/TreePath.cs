#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>
    /// A tree item of a TwinCAT solution, addressed independently of the IDE's UI language.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A path has an optional TwinCAT <see cref="Project"/> (the project in the solution; <c>null</c> means the
    /// only one), a <see cref="Root"/> shortcut of the System Manager tree such as <c>TIPC</c> (PLC), <c>TIID</c>
    /// (I/O) or <c>TIRC</c> (real-time), and the names of the items below it.
    /// </para>
    /// <para>
    /// Below a PLC (<c>TIPC^Plc1</c>) the nested PLC project node is never part of the path: its name is localized
    /// ("Plc1 Project", "Plc1 Projekt"). <c>TIPC^Plc1^POUs^MAIN</c> is the POU <c>MAIN</c> in the folder <c>POUs</c>
    /// of the PLC <c>Plc1</c>, whatever the UI language; a host resolves the nested project itself.
    /// </para>
    /// <para>
    /// The text form is <c>[Project:]Root^Name^Name</c>, for example <c>Machine:TIPC^Plc1^POUs^MAIN</c>.
    /// Names are compared ordinally (case-sensitive), as the Automation Interface does.
    /// </para>
    /// </remarks>
    public sealed class TreePath : IEquatable<TreePath>
    {
        /// <summary>The root shortcut of the PLC configuration.</summary>
        public const string PlcRoot = "TIPC";

        /// <summary>Separates the root and the names in the text form.</summary>
        public const char Separator = '^';

        /// <summary>Separates the project from the rest in the text form.</summary>
        public const char ProjectSeparator = ':';

        TreePath(string? project, string root, IReadOnlyList<string> segments)
        {
            Project = project;
            Root = root;
            Segments = segments;
        }

        /// <summary>
        /// A path below <paramref name="root"/> in the TwinCAT project <paramref name="project"/>
        /// (<c>null</c>: the only project).
        /// </summary>
        /// <exception cref="ArgumentException">
        /// A name is empty or contains <c>^</c>, or the project or the root contains <c>:</c>.
        /// </exception>
        public static TreePath Create(string? project, string root, IEnumerable<string>? segments)
        {
            if (project != null)
            {
                if (project.Length == 0 || project.IndexOf(ProjectSeparator) >= 0 || project.IndexOf(Separator) >= 0)
                    throw new ArgumentException($"'{project}' is not a valid project name.", nameof(project));
            }

            ValidateName(root, nameof(root));
            if (root.IndexOf(ProjectSeparator) >= 0)
                throw new ArgumentException($"'{root}' is not a valid root: it contains '{ProjectSeparator}'.", nameof(root));

            var list = (segments ?? Enumerable.Empty<string>()).ToList();
            foreach (var segment in list)
                ValidateName(segment, nameof(segments));

            return new TreePath(project, root, list.AsReadOnly());
        }

        /// <summary>A path below <paramref name="root"/> in the only TwinCAT project of the solution.</summary>
        public static TreePath Create(string root, params string[] segments) => Create(null, root, segments);

        /// <summary>
        /// The PLC <paramref name="plcName"/>, or an item below it when <paramref name="segments"/> are given.
        /// The nested PLC project node is left out: <c>Plc("Plc1", "POUs", "MAIN")</c>.
        /// </summary>
        public static TreePath Plc(string plcName, params string[] segments)
        {
            ValidateName(plcName, nameof(plcName));
            return Create(null, PlcRoot, new[] { plcName }.Concat(segments ?? Array.Empty<string>()));
        }

        /// <summary>
        /// Reads the text form <c>[Project:]Root^Name^Name</c>.
        /// </summary>
        /// <exception cref="FormatException">The text is not a valid path.</exception>
        public static TreePath Parse(string? text)
        {
            if (!TryParse(text, out var path, out var error))
                throw new FormatException(error);

            return path!;
        }

        /// <summary>Reads the text form <c>[Project:]Root^Name^Name</c>; false when it is not a valid path.</summary>
        public static bool TryParse(
            string? text,
#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_0_OR_GREATER
            [NotNullWhen(true)]
#endif
            out TreePath? path) => TryParse(text, out path, out _);

        static bool TryParse(string? text, out TreePath? path, out string error)
        {
            path = null;
            if (text == null || text.Length == 0)
            {
                error = "A tree path must not be empty.";
                return false;
            }

            string? project = null;
            var rest = text;
            var firstSeparator = text.IndexOf(Separator);
            var projectEnd = text.IndexOf(ProjectSeparator);
            if (projectEnd >= 0 && (firstSeparator < 0 || projectEnd < firstSeparator))
            {
                project = text.Substring(0, projectEnd);
                rest = text.Substring(projectEnd + 1);
            }

            var parts = rest.Split(Separator);
            try
            {
                path = Create(project, parts[0], parts.Skip(1));
                error = string.Empty;
                return true;
            }
            catch (ArgumentException ex)
            {
                error = $"'{text}' is not a valid tree path: {ex.Message}";
                return false;
            }
        }

        static void ValidateName(string? name, string parameter)
        {
            if (name == null || name.Length == 0)
                throw new ArgumentException("A name in a tree path must not be empty.", parameter);

            if (name.IndexOf(Separator) >= 0)
                throw new ArgumentException($"'{name}' contains '{Separator}', which separates names in a tree path.", parameter);
        }

        /// <summary>The TwinCAT project in the solution; <c>null</c> means the only one.</summary>
        public string? Project { get; }

        /// <summary>The root shortcut, for example <c>TIPC</c>.</summary>
        public string Root { get; }

        /// <summary>The names below <see cref="Root"/>; for a PLC path the first one is the PLC.</summary>
        public IReadOnlyList<string> Segments { get; }

        /// <summary>The last name of the path, or <see cref="Root"/> when it has none.</summary>
        public string Name => Segments.Count > 0 ? Segments[Segments.Count - 1] : Root;

        /// <summary>Whether the path is a PLC or an item inside one (<c>TIPC^Plc1...</c>).</summary>
        public bool IsPlc => string.Equals(Root, PlcRoot, StringComparison.Ordinal) && Segments.Count > 0;

        /// <summary>The PLC's name for a PLC path, otherwise <c>null</c>.</summary>
        public string? PlcName => IsPlc ? Segments[0] : null;

        /// <summary>The PLC this path is in (<c>TIPC^Plc1</c>), or <c>null</c> when it is not a PLC path.</summary>
        public TreePath? ContainingPlc => IsPlc ? new TreePath(Project, Root, Segments.Take(1).ToList().AsReadOnly()) : null;

        /// <summary>The parent item, or <c>null</c> for a root.</summary>
        public TreePath? Parent => Segments.Count == 0
            ? null
            : new TreePath(Project, Root, Segments.Take(Segments.Count - 1).ToList().AsReadOnly());

        /// <summary>The child <paramref name="name"/> of this item.</summary>
        public TreePath Child(string name)
        {
            ValidateName(name, nameof(name));
            return new TreePath(Project, Root, Segments.Concat(new[] { name }).ToList().AsReadOnly());
        }

        /// <summary>The same item in the TwinCAT project <paramref name="project"/> (<c>null</c>: the only one).</summary>
        public TreePath InProject(string? project) => Create(project, Root, Segments);

        /// <summary>The text form, <c>[Project:]Root^Name^Name</c>.</summary>
        public override string ToString()
        {
            var path = string.Join(Separator.ToString(), new[] { Root }.Concat(Segments));
            return Project == null ? path : Project + ProjectSeparator + path;
        }

        /// <inheritdoc/>
        public bool Equals(TreePath? other)
        {
            if (other is null)
                return false;

            return string.Equals(Project, other.Project, StringComparison.Ordinal)
                && string.Equals(Root, other.Root, StringComparison.Ordinal)
                && Segments.SequenceEqual(other.Segments, StringComparer.Ordinal);
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as TreePath);

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(ToString());

        /// <summary>Whether both paths name the same item.</summary>
        public static bool operator ==(TreePath? left, TreePath? right) => left is null ? right is null : left.Equals(right);

        /// <summary>Whether the paths name different items.</summary>
        public static bool operator !=(TreePath? left, TreePath? right) => !(left == right);
    }
}
