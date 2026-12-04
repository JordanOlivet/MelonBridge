"""Unit tests of the metadata decoding of mod_inventory.py, on hand-built blobs: no mod DLL needed (ADR-002)."""
from __future__ import annotations

from types import SimpleNamespace

import mod_inventory
import pytest

SYSTEM_ACTION = SimpleNamespace(TypeNamespace="System", TypeName="Action", ResolutionScope=None)
IL2CPP_ACTION = SimpleNamespace(TypeNamespace="Il2CppSystem", TypeName="Action", ResolutionScope=None)
GLOBAL_TYPE = SimpleNamespace(TypeNamespace="", TypeName="AreaInfo")
TABLES = SimpleNamespace(TypeRef=SimpleNamespace(rows=[SYSTEM_ACTION, IL2CPP_ACTION]), TypeDef=SimpleNamespace(rows=[GLOBAL_TYPE]))
# TypeDefOrRef coded indexes (ECMA-335 II.24.2.6): row << 2 | table, table 0 TypeDef, 1 TypeRef.
TYPE_DEF_1, TYPE_REF_1, TYPE_REF_2 = 0x04, 0x05, 0x09


def read(blob: bytes) -> str:
    return mod_inventory.SignatureReader(TABLES, blob).member()


def test_compressed_uint_reads_one_two_and_four_bytes() -> None:
    assert mod_inventory.compressed_uint(bytes([0x03]), 0) == (3, 1)
    assert mod_inventory.compressed_uint(bytes([0x80, 0x80]), 0) == (0x80, 2)
    assert mod_inventory.compressed_uint(bytes([0xC0, 0x00, 0x40, 0x00]), 0) == (0x4000, 4)


def test_method_signature_with_generic_instance_and_array() -> None:
    # instance void M<1>(List<!!0>[], ref int): HASTHIS|GENERIC, 1 generic parameter, 2 parameters.
    blob = bytes([0x30, 0x01, 0x02, 0x01, 0x1D, 0x15, 0x12, TYPE_REF_1, 0x01, 0x1E, 0x00, 0x10, 0x08])
    assert read(blob) == "<1>(System.Action<!!0>[], ref int) -> void"


def test_static_method_signature() -> None:
    assert read(bytes([0x00, 0x01, 0x0E, 0x0E])) == "static (string) -> string"


def test_type_refs_keep_their_namespace_so_il2cpp_types_tell_apart() -> None:
    assert read(bytes([0x06, 0x12, TYPE_REF_1])) == ": System.Action"
    assert read(bytes([0x06, 0x12, TYPE_REF_2])) == ": Il2CppSystem.Action"


def test_type_def_of_the_global_namespace_has_no_leading_dot() -> None:
    assert read(bytes([0x06, 0x12, TYPE_DEF_1])) == ": AreaInfo"


def test_unsupported_element_type_fails_instead_of_losing_its_place() -> None:
    # void M(int[,], string): ELEMENT_TYPE_ARRAY (0x14) carries a shape the reader does not decode.
    with pytest.raises(ValueError, match="0x14"):
        read(bytes([0x00, 0x02, 0x01, 0x14, 0x08, 0x02, 0x00, 0x00, 0x0E]))


def test_attribute_arguments_keep_an_empty_string_and_a_null() -> None:
    blob = bytes([0x01, 0x00, 0x00, 0xFF, 0x04]) + b"game" + bytes([0x00, 0x00])
    assert mod_inventory.attribute_arguments(blob, ["string", "string", "string"]) == ['""', "null", '"game"']


def test_attribute_arguments_read_fixed_size_values() -> None:
    blob = bytes([0x01, 0x00, 0x01, 0x2A, 0x00, 0x00, 0x00, 0x00, 0x00])
    assert mod_inventory.attribute_arguments(blob, ["bool", "int"]) == ["true", "42"]


def test_attribute_arguments_fail_on_an_unsupported_parameter_type() -> None:
    with pytest.raises(ValueError, match="object"):
        mod_inventory.attribute_arguments(bytes([0x01, 0x00, 0x00]), ["object"])


def test_a_file_that_is_not_a_module_fails_the_run(tmp_path, capsys) -> None:
    not_a_module = tmp_path / "README.dll"
    not_a_module.write_text("Simply place the dll into your game's mod folder")
    assert mod_inventory.main([str(tmp_path)]) == 1
    assert "README.dll" in capsys.readouterr().err


def test_a_missing_path_fails_the_run(tmp_path) -> None:
    assert mod_inventory.main([str(tmp_path / "missing")]) == 1


def test_a_folder_also_yields_disabled_mods(tmp_path) -> None:
    for name in ("A.dll", "B.dll_disabled", "notes.txt"):
        (tmp_path / name).write_text("")
    assert [path.name for path in mod_inventory.mod_files([tmp_path])] == ["A.dll", "B.dll_disabled"]
