"""Response-file loading and $(param) substitution.

A response file lists ``includes`` (shared config under buildconfig/include)
and its own ``params``. Includes are merged in order, then the response file's
params are applied on top, then any command-line overrides.
"""

from __future__ import annotations

import getpass
import re
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import yaml

PARAM_PATTERN = re.compile(r"\$\(([A-Za-z_][A-Za-z0-9_]*)\)")
MAX_SUBSTITUTION_DEPTH = 10


class ProjectDefError(Exception):
    """Raised for malformed config or missing parameters."""


@dataclass(frozen=True)
class Project:
    name: str
    path: Path
    manifest: Path


def _read_yaml(path: Path) -> dict[str, Any]:
    with path.open(encoding="utf-8") as fh:
        data = yaml.safe_load(fh) or {}
    if not isinstance(data, dict):
        raise ProjectDefError(f"{path}: top level must be a mapping")
    return data


def _merge(dst: dict[str, Any], src: dict[str, Any]) -> None:
    """Merge ``src`` into ``dst``. Mapping values merge one level deep; others replace."""
    for key, value in src.items():
        if isinstance(value, dict) and isinstance(dst.get(key), dict):
            dst[key].update(value)
        else:
            dst[key] = value


def load_includes(paths: list[str], root: Path, seen: list[str] = []) -> dict[str, Any]:
    """Merge include files in order; later files win.

    Files that were already merged are skipped so that diamond includes
    (two files including the same shared file) don't apply it twice.
    """
    merged: dict[str, Any] = {}
    for rel in paths:
        if rel in seen:
            continue
        seen.append(rel)
        data = _read_yaml(root / rel)
        nested = data.pop("includes", [])
        _merge(merged, load_includes(nested, root, seen))
        _merge(merged, data)
    return merged


class ProjectDefs:
    """Resolved configuration for one buildsystem run."""

    def __init__(
        self,
        resp_path: Path,
        repo_root: Path,
        overrides: dict[str, str] | None = None,
    ) -> None:
        resp = _read_yaml(resp_path)
        config = load_includes(resp.pop("includes", []), repo_root)
        _merge(config, resp)

        params: dict[str, Any] = config.get("params", {})
        params.setdefault("USERNAME", getpass.getuser())
        params.update(overrides or {})

        self.repo_root = repo_root
        self.params = params
        self._projects: dict[str, dict[str, str]] = config.get("projects", {})
        self._workspaces: dict[str, list[str]] = config.get("workspaces", {})

    @property
    def cluster_name(self) -> str:
        return self.get_param("clustername")

    def get_param(self, name: str, default: str | None = None) -> str:
        """Return a fully substituted parameter value."""
        if name not in self.params:
            if default is None:
                raise ProjectDefError(f"missing required param '{name}'")
            return default
        return self.substitute(str(self.params[name]))

    def substitute(self, text: str) -> str:
        """Replace every $(name) in ``text``, resolving nested references."""
        for _ in range(MAX_SUBSTITUTION_DEPTH):
            replaced = PARAM_PATTERN.sub(self._lookup, text)
            if replaced == text:
                return replaced
            text = replaced
        raise ProjectDefError(f"substitution did not converge (cycle?): {text}")

    def _lookup(self, match: re.Match[str]) -> str:
        name = match.group(1)
        if name not in self.params:
            raise ProjectDefError(f"missing required param '{name}'")
        return str(self.params[name])

    def project(self, name: str) -> Project:
        try:
            entry = self._projects[name]
        except KeyError:
            raise ProjectDefError(f"unknown project '{name}'") from None
        return Project(
            name=name,
            path=self.repo_root / entry["path"],
            manifest=self.repo_root / entry["manifest"],
        )

    def projects_for(self, workspace: str, items: list[str] | None = None) -> list[Project]:
        """Projects in ``workspace`` (in deploy order), optionally filtered to ``items``."""
        if workspace not in self._workspaces:
            raise ProjectDefError(f"unknown workspace '{workspace}'")
        names = self._workspaces[workspace]
        if items:
            unknown = set(items) - set(names)
            if unknown:
                raise ProjectDefError(f"not in workspace '{workspace}': {sorted(unknown)}")
            names = [n for n in names if n in items]
        return [self.project(n) for n in names]
