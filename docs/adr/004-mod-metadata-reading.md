# ADR-004 — Read the mods' metadata with dnfile, test the tools with pytest

**Date**: 2026-12-04 · **Status**: accepted

R-2 needs the MelonLoader API each mod references, with each overload's signature, without decompiling the mods (ADR-001), and again each time a mod is added or updated.

## Decision

- `tools/mod_inventory.py` reads the ECMA-335 metadata tables of a mod with dnfile (pinned, declared in the script's inline metadata, run by `uv run`). It decodes the member signatures and the custom attribute arguments itself (ECMA-335 II.23); an element it does not decode is a warning, never a guess.
- The Python tools' unit tests are `tools/test_*.py`, run by pytest (pinned) through `uvx` in the check, on hand-built blobs: no mod DLL enters the repository (ADR-002). This is the unit test step ADR-003 announced; the bridge's xUnit project joins it with R-4.

## Rejected alternatives

- A byte grep of the DLLs, as at the bootstrap: it finds names, not which type owns them nor their overloads, and it reported a `MelonEvents` that no mod references.
- A C# tool on `System.Reflection.Metadata`: the same reading at the cost of a second project and a build; the check already runs Python through uv.
- A decompiler (ILSpy, dnSpy): it reads the mods' code, which ADR-001 forbids.
