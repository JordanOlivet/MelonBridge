# /// script
# requires-python = ">=3.11"
# dependencies = ["dnfile==0.15.1"]
# ///
"""List what MelonLoader mods reference, from their metadata only (ADR-001: no decompiling).

    uv run tools/mod_inventory.py <Mods folder or DLL>...

For each mod: its assembly references, its assembly attributes, the MelonLoader types and
members it references, and the methods its MelonMod or MelonPlugin subclasses define (the
lifecycle callbacks it overrides). Ends with the union over all mods: the API the bridge
must provide.
"""
from __future__ import annotations

import struct
import sys
from collections import defaultdict
from pathlib import Path

import dnfile

# Assemblies whose referenced members the bridge provides, or must match the version of.
API_ASSEMBLIES = ("MelonLoader", "0Harmony", "Il2CppInterop.Runtime", "Il2CppInterop.Common")
# The overridable callbacks of MelonBase, MelonMod and MelonPlugin, read from MelonLoader 0.7.3's
# metadata. An override is a MethodDef of the mod, not a MemberRef, so it is matched by name.
CALLBACKS = frozenset({
    "OnApplicationLateStart", "OnApplicationQuit", "OnApplicationStart", "OnDeinitializeMelon",
    "OnEarlyInitializeMelon", "OnFixedUpdate", "OnGUI", "OnInitializeMelon", "OnLateInitializeMelon",
    "OnLateUpdate", "OnModSettingsApplied", "OnPreSupportModule", "OnPreferencesLoaded",
    "OnPreferencesSaved", "OnUpdate", "OnLevelWasInitialized", "OnLevelWasLoaded",
    "OnSceneWasInitialized", "OnSceneWasLoaded", "OnSceneWasUnloaded", "OnApplicationEarlyStart",
    "OnApplicationStarted", "OnPreInitialization", "OnPreModsLoaded",
})


def scope_assembly(type_ref) -> str:
    """The assembly a TypeRef resolves to, following nested type references outward."""
    scope = type_ref.ResolutionScope
    while scope is not None and scope.table is not None and scope.table.name == "TypeRef":
        type_ref = scope.row
        scope = type_ref.ResolutionScope
    if scope is None or scope.table is None:
        return "?"
    if scope.table.name == "AssemblyRef":
        return str(scope.row.Name)
    return scope.table.name


def type_ref_name(type_ref) -> str:
    name = f"{type_ref.TypeNamespace}.{type_ref.TypeName}" if str(type_ref.TypeNamespace) else str(type_ref.TypeName)
    scope = type_ref.ResolutionScope
    if scope is not None and scope.table is not None and scope.table.name == "TypeRef":
        return f"{type_ref_name(scope.row)}/{type_ref.TypeName}"
    return name


def blob_bytes(heap_item) -> bytes:
    """The raw bytes of a #Blob heap item, which dnfile gives wrapped or bare depending on the column."""
    return bytes(heap_item.value if hasattr(heap_item, "value") else heap_item)


def compressed_uint(data: bytes, offset: int) -> tuple[int, int]:
    first = data[offset]
    if first & 0x80 == 0:
        return first, offset + 1
    if first & 0xC0 == 0x80:
        return ((first & 0x3F) << 8) | data[offset + 1], offset + 2
    return ((first & 0x1F) << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3], offset + 4


def ser_strings(blob: bytes) -> list[str]:
    """The leading string (or Type) arguments of a custom attribute blob, read until one is not a string."""
    if len(blob) < 2 or struct.unpack_from("<H", blob)[0] != 1:
        return []
    values, offset = [], 2
    while offset < len(blob):
        if blob[offset] == 0xFF:
            values.append("null")
            offset += 1
            continue
        length, start = compressed_uint(blob, offset)
        if length == 0 or start + length > len(blob):
            break
        try:
            values.append(blob[start:start + length].decode("utf-8"))
        except UnicodeDecodeError:
            break
        offset = start + length
    return values


def generic_type_spec_name(pe: dnfile.dnPE, spec) -> tuple[str, str] | None:
    """The TypeRef name behind a generic instantiation TypeSpec (MelonPreferences_Entry<T>), when it is one."""
    blob = blob_bytes(spec.Signature)
    if not blob or blob[0] != 0x15:
        return None
    coded, _ = compressed_uint(blob, 2)
    table, index = coded & 0x3, coded >> 2
    if table != 1:
        return None
    type_ref = pe.net.mdtables.TypeRef.rows[index - 1]
    return type_ref_name(type_ref), scope_assembly(type_ref)


PRIMITIVES = {
    0x01: "void", 0x02: "bool", 0x03: "char", 0x04: "sbyte", 0x05: "byte", 0x06: "short", 0x07: "ushort",
    0x08: "int", 0x09: "uint", 0x0A: "long", 0x0B: "ulong", 0x0C: "float", 0x0D: "double", 0x0E: "string",
    0x16: "TypedReference", 0x18: "IntPtr", 0x19: "UIntPtr", 0x1C: "object",
}


class SignatureReader:
    """Reads a member signature blob (ECMA-335 II.23.2) into C#-like text, so overloads tell apart."""

    def __init__(self, pe: dnfile.dnPE, blob: bytes) -> None:
        self.tables = pe.net.mdtables
        self.blob = blob
        self.offset = 0

    def uint(self) -> int:
        value, self.offset = compressed_uint(self.blob, self.offset)
        return value

    def type_def_or_ref(self) -> str:
        coded = self.uint()
        table, index = coded & 0x3, coded >> 2
        if table == 0:
            row = self.tables.TypeDef.rows[index - 1]
            return f"{row.TypeNamespace}.{row.TypeName}"
        if table == 1:
            return type_ref_name(self.tables.TypeRef.rows[index - 1]).split(".")[-1]
        return "typespec"

    def type(self) -> str:
        element = self.blob[self.offset]
        self.offset += 1
        if element in PRIMITIVES:
            return PRIMITIVES[element]
        if element in (0x11, 0x12):
            return self.type_def_or_ref()
        if element in (0x0F, 0x10, 0x1D, 0x45):
            inner = self.type()
            return {0x0F: f"{inner}*", 0x10: f"ref {inner}", 0x1D: f"{inner}[]", 0x45: inner}[element]
        if element in (0x13, 0x1E):
            return ("!" if element == 0x13 else "!!") + str(self.uint())
        if element == 0x15:
            self.offset += 1
            name = self.type_def_or_ref()
            arguments = [self.type() for _ in range(self.uint())]
            return f"{name}<{', '.join(arguments)}>"
        if element in (0x1F, 0x20):
            self.type_def_or_ref()
            return self.type()
        return f"0x{element:02X}"

    def member(self) -> str:
        flags = self.blob[0]
        self.offset = 1
        if flags & 0x0F == 0x06:
            return f": {self.type()}"
        generic = f"<{self.uint()}>" if flags & 0x10 else ""
        count = self.uint()
        returned = self.type()
        parameters = [self.type() for _ in range(count)]
        static = "" if flags & 0x20 else "static "
        return f"{generic}({', '.join(parameters)}) -> {static}{returned}"


def signature(pe: dnfile.dnPE, member) -> str:
    try:
        return SignatureReader(pe, blob_bytes(member.Signature)).member()
    except (IndexError, KeyError) as error:
        print(f"warning: cannot read the signature of {member.Name}: {error!r}", file=sys.stderr)
        return "(?)"


def inspect(path: Path) -> dict:
    pe = dnfile.dnPE(str(path))
    tables = pe.net.mdtables
    report: dict = {"file": path.name, "refs": [], "attributes": [], "types": defaultdict(set), "members": defaultdict(set), "overrides": {}}
    assembly = tables.Assembly.rows[0] if tables.Assembly else None
    if assembly is not None:
        report["assembly"] = f"{assembly.Name} {assembly.MajorVersion}.{assembly.MinorVersion}.{assembly.BuildNumber}.{assembly.RevisionNumber}"
    for ref in tables.AssemblyRef or []:
        report["refs"].append(f"{ref.Name} {ref.MajorVersion}.{ref.MinorVersion}.{ref.BuildNumber}.{ref.RevisionNumber}")

    type_refs = tables.TypeRef.rows if tables.TypeRef else []
    for type_ref in type_refs:
        owner = scope_assembly(type_ref)
        if owner in API_ASSEMBLIES:
            report["types"][owner].add(type_ref_name(type_ref))

    for member in tables.MemberRef or []:
        parent = member.Class
        if parent is None or parent.table is None:
            continue
        if parent.table.name == "TypeRef":
            owner, type_name = scope_assembly(parent.row), type_ref_name(parent.row)
        elif parent.table.name == "TypeSpec":
            resolved = generic_type_spec_name(pe, parent.row)
            if resolved is None:
                continue
            type_name, owner = resolved[0] + "<>", resolved[1]
        else:
            continue
        if owner in API_ASSEMBLIES:
            report["members"][owner].add(f"{type_name}::{member.Name}{signature(pe, member)}")

    for attribute in tables.CustomAttribute or []:
        parent = attribute.Parent
        if parent is None or parent.table is None or parent.table.name != "Assembly":
            continue
        ctor = attribute.Type.row
        if ctor is None or not hasattr(ctor, "Class") or ctor.Class.table.name != "TypeRef":
            continue
        type_ref = ctor.Class.row
        if scope_assembly(type_ref) != "MelonLoader":
            continue
        report["attributes"].append(f"{type_ref.TypeName}({', '.join(ser_strings(blob_bytes(attribute.Value)))})")

    melon_bases = {"MelonLoader.MelonMod", "MelonLoader.MelonPlugin"}
    type_defs = tables.TypeDef.rows if tables.TypeDef else []
    for type_def in type_defs:
        extends = type_def.Extends
        if extends is None or extends.table is None or extends.table.name != "TypeRef":
            continue
        if type_ref_name(extends.row) not in melon_bases:
            continue
        methods = sorted({str(m.row.Name) for m in type_def.MethodList if m.row is not None} & CALLBACKS)
        report["overrides"][f"{type_def.TypeNamespace}.{type_def.TypeName} : {type_ref_name(extends.row)}"] = methods
    return report


def print_report(report: dict) -> None:
    print(f"## {report['file']} ({report.get('assembly', '?')})")
    print("references: " + ", ".join(sorted(report["refs"])))
    for attribute in report["attributes"]:
        print(f"attribute: {attribute}")
    for melon_type, methods in report["overrides"].items():
        print(f"melon: {melon_type}: {', '.join(methods)}")
    for owner in API_ASSEMBLIES:
        if report["types"][owner] or report["members"][owner]:
            print(f"{owner} types: {', '.join(sorted(report['types'][owner]))}")
            print(f"{owner} members: {', '.join(sorted(report['members'][owner]))}")
    print()


def main() -> int:
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    paths: list[Path] = []
    for argument in sys.argv[1:]:
        target = Path(argument)
        paths.extend(sorted(target.glob("*.dll")) if target.is_dir() else [target])
    union: dict[str, dict[str, set[str]]] = defaultdict(lambda: defaultdict(set))
    for path in paths:
        try:
            report = inspect(path)
        except (dnfile.errors.dnFormatError, OSError, IndexError, AttributeError) as error:
            print(f"## {path.name}: cannot read its metadata: {error!r}\n")
            continue
        print_report(report)
        for owner in API_ASSEMBLIES:
            for member in report["members"][owner]:
                union[owner][member].add(path.stem)
            for type_name in report["types"][owner]:
                union[owner][type_name].add(path.stem)
        for methods in report["overrides"].values():
            for method in methods:
                union["callbacks"][method].add(path.stem)
    print("# Union: name -> mods")
    for owner in ("callbacks", *API_ASSEMBLIES):
        for name in sorted(union[owner]):
            print(f"{owner}  {name}  [{len(union[owner][name])}] {', '.join(sorted(union[owner][name]))}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
