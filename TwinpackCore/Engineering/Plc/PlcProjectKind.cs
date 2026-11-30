using System;

namespace Twinpack.Engineering.Plc
{
    /// <summary>
    /// The PLC engine a project is written for.
    /// </summary>
    public enum PlcProjectKind
    {
        /// <summary>Not a PLC project Twinpack recognizes.</summary>
        Unknown = 0,

        /// <summary>A TwinCAT 3 PLC project (CODESYS based), project file <c>*.plcproj</c>.</summary>
        Classic = 1,
    }

    /// <summary>
    /// Tells the <see cref="PlcProjectKind"/> of a project.
    /// </summary>
    public static class PlcProjectKinds
    {
        const string ClassicProjectExtension = ".plcproj";

        /// <summary>
        /// The kind of the project in <paramref name="path"/>: <see cref="PlcProjectKind.Classic"/> for a
        /// <c>*.plcproj</c> file (any case), <see cref="PlcProjectKind.Unknown"/> for anything else, including
        /// <c>null</c>. Only the file name is looked at; the file is not read and need not exist.
        /// </summary>
        public static PlcProjectKind FromProjectFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return PlcProjectKind.Unknown;

            return path.Trim().EndsWith(ClassicProjectExtension, StringComparison.OrdinalIgnoreCase)
                ? PlcProjectKind.Classic
                : PlcProjectKind.Unknown;
        }
    }
}
