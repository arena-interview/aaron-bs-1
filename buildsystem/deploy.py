"""Render and apply Kubernetes manifests for projects."""

from __future__ import annotations

import logging
import subprocess
from pathlib import Path

from buildsystem.projectdef import Project, ProjectDefError, ProjectDefs
from buildsystem.utils import run_cmd

log = logging.getLogger("buildsystem")


def render_manifest(defs: ProjectDefs, project: Project) -> Path:
    """Substitute params into the project's manifest; returns the rendered path."""
    rendered = defs.substitute(project.manifest.read_text(encoding="utf-8"))
    out_dir = defs.repo_root / "build" / "rendered"
    out_dir.mkdir(parents=True, exist_ok=True)
    out_path = out_dir / f"{project.name}.yaml"
    out_path.write_text(rendered, encoding="utf-8")
    return out_path


def kubectl(defs: ProjectDefs, *args: str) -> list[str]:
    """Build a kubectl command pinned to this run's cluster context and namespace."""
    return [
        "kubectl",
        "--context", defs.cluster_name,
        "--namespace", defs.get_param("namespace"),
        *args,
    ]


def deploy_project(defs: ProjectDefs, project: Project, dry_run: bool = False) -> int:
    """Render and apply one project. Returns 0 on success, 1 on failure."""
    try:
        manifest = render_manifest(defs, project)
    except ProjectDefError as exc:
        log.error("failed to render %s: %s", project.name, exc)
        return 1

    if dry_run:
        log.info("dry run: rendered %s to %s", project.name, manifest)
        return 0

    try:
        run_cmd(kubectl(defs, "apply", "-f", str(manifest)))
    except subprocess.CalledProcessError as exc:
        log.error("kubectl apply failed for %s: %s", project.name, exc.stderr)
        return 1

    log.info("deployed %s", project.name)
    return 0


def deploy_all(defs: ProjectDefs, projects: list[Project], dry_run: bool = False) -> int:
    """Deploy projects in order, stopping at the first failure."""
    for project in projects:
        rc = deploy_project(defs, project, dry_run=dry_run)
        if rc != 0:
            return rc
    return 0
