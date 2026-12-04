# Twinpack.Engineering

Public contracts that Zeugwerk's engineering tools (Twinpack, DevTools/zkmake, Creator, plcsense) share:

- `Twinpack.Engineering.Plc`: `PlcProjectKind`, the PLC engine a project is written for.
- `Twinpack.Engineering.Processes`: running external programs (`IProcessRunner`, `ProcessRunner`, `CommandLine`).
- `Twinpack.Engineering.Packages`: `IPackageInstaller`, installing libraries for a headless automation interface.
- `Twinpack.Engineering.Hosting`: the host port for TwinCAT. `ITwinCatHost` is how an engine reads and changes what an IDE
  owns (tree items, POU text, library references, project variants, save) without referencing the IDE; host adapters
  implement it for TcXaeShell (Automation Interface) or headless (files on disk). Tree items are addressed by
  `TreePath`, which leaves out the localized nested PLC project node. Text writes are compare-and-swap on
  `TextHash` and do not write into an object that is open in an editor unless the caller allows it.
  `HostCapabilities` says what a host can do. Adding an operation to `ITwinCatHost` is a breaking change.

Rules:

- This is public API of Twinpack.15, Twinpack.17 and Twinpack.Net. Within a major version, changes only add.
  Removing or changing a public type or member needs a new major version.
- The Twinpack extension in TcXaeShell does not run process tools. `ProcessRunner` is for headless hosts and tools.
- Licence: GPL-3.0, like the rest of Twinpack. Contributions from outside Zeugwerk need the contributor licence
  agreement (see CONTRIBUTING.md).
