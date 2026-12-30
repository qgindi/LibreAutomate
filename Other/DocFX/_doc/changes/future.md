# Version 1..0 (2026-)

## Editor

Multiple channels in the **Output** panel.

New tools:
- .

New cookbook recipes:
- .

Improved:
- Portable LA tool: choose .NET runtimes to install.

Fixed bugs:
- On exception in a `preBuild` or `postBuild` script, shows an error dialog instead of printing the exception info.

## Library

New classes:
- `PrintChannel`.

New members:
- `print.defaultChannel`.
- `computer.tickCountOfLastInput`.
- `filesystem`: `mirrorCopyFile`, `mirrorCopyDirectory`.

Added more `regexp` functions that avoid memory allocations. They use the new value type `RXValueMatch` instead of `RXMatch`. The existing replacement functions also reduce memory allocations significantly.

New parameters:
- .

Improved:
- Improvements in `filesystem`, `filesystem.more` and `Path2` classes.

Fixed bugs:
- .

### Breaking changes

Changed the delegate type of `regexp.addReplaceFunc`. Edit the callback function.