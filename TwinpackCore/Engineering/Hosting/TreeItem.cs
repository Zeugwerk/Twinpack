#nullable enable
using System;

namespace Twinpack.Engineering.Hosting
{
    /// <summary>A tree item, as returned by <see cref="IEngineeringHost.LookupAsync"/>.</summary>
    public sealed class TreeItem
    {
        /// <summary>A tree item.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is <c>null</c>.</exception>
        public TreeItem(TreePath path, int itemType, int subType, bool hasDeclaration, bool hasImplementation)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            ItemType = itemType;
            SubType = subType;
            HasDeclaration = hasDeclaration;
            HasImplementation = hasImplementation;
        }

        /// <summary>The item's path.</summary>
        public TreePath Path { get; }

        /// <summary>The item's name, the last name of <see cref="Path"/>.</summary>
        public string Name => Path.Name;

        /// <summary>The item type as the Automation Interface numbers it (<c>TREEITEMTYPES</c>).</summary>
        public int ItemType { get; }

        /// <summary>The item sub type as the Automation Interface numbers it.</summary>
        public int SubType { get; }

        /// <summary>Whether the item has a declaration (<see cref="TextPart.Declaration"/>).</summary>
        public bool HasDeclaration { get; }

        /// <summary>
        /// Whether the item has an implementation (<see cref="TextPart.Implementation"/>). Also true for a
        /// graphical implementation, which <see cref="IEngineeringHost.GetTextAsync"/> cannot read.
        /// </summary>
        public bool HasImplementation { get; }
    }
}
