# Twinpack.Engineering

Public contracts that Zeugwerk's engineering tools (Twinpack, DevTools/zkmake, Creator, plcsense) share:

- `Twinpack.Engineering.Plc`: `PlcProjectKind`, the PLC engine a project is written for.
- `Twinpack.Engineering.Processes`: running external programs (`IProcessRunner`, `ProcessRunner`, `CommandLine`).
- `Twinpack.Engineering.Packages`: `IPackageInstaller`, installing libraries for a headless automation interface.

Rules:

- This is public API of Twinpack.15, Twinpack.17 and Twinpack.Net. Within a major version, changes only add.
  Removing or changing a public type or member needs a new major version.
- The Twinpack extension in TcXaeShell does not run process tools. `ProcessRunner` is for headless hosts and tools.
- Licence: GPL-3.0, like the rest of Twinpack. Contributions from outside Zeugwerk need the contributor licence
  agreement (see CONTRIBUTING.md).
