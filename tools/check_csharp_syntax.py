#!/usr/bin/env python3
"""Optional parse-only check; requires tree_sitter and tree_sitter_c_sharp.
A parser can't prove Unity API compatibility, shader compilation, or runtime correctness.
"""
from pathlib import Path
from tree_sitter import Parser, Language
import tree_sitter_c_sharp

asset_root = Path(__file__).resolve().parents[1] / "UnityImport" / "Assets"
parser = Parser(Language(tree_sitter_c_sharp.language()))
failures = 0
for path in sorted(asset_root.rglob("*.cs")):
    tree = parser.parse(path.read_bytes())
    stack, errors = [tree.root_node], []
    while stack:
        node = stack.pop()
        if node.type == "ERROR" or node.is_missing:
            errors.append((node.type, node.start_point, node.end_point))
        stack.extend(node.children)
    print("PASS" if not errors else "FAIL", path.name, errors)
    failures += len(errors)
raise SystemExit(1 if failures else 0)
