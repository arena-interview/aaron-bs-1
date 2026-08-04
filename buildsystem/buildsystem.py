"""Entry point: python -m buildsystem.buildsystem --resp <file> [options]"""

from __future__ import annotations

import argparse
import logging
import sys
from pathlib import Path

from buildsystem.deploy import deploy_all
from buildsystem.projectdef import ProjectDefError, ProjectDefs

REPO_ROOT = Path(__file__).resolve().parent.parent
log = logging.getLogger("buildsystem")


def parse_params(raw: str | None) -> dict[str, str]:
    """Parse ``key=val,key2=val2`` into a dict."""
    if not raw:
        return {}
    params: dict[str, str] = {}
    for pair in raw.split(","):
        key, sep, value = pair.partition("=")
        if not sep or not key.strip():
            raise argparse.ArgumentTypeError(f"bad --params entry: '{pair}'")
        params[key.strip()] = value.strip()
    return params


def build_arg_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Mystic buildsystem")
    parser.add_argument("--resp", required=True, type=Path, help="response file")
    parser.add_argument("-w", "--workspace", default="game")
    parser.add_argument("-i", "--items", help="comma-separated subset of the workspace")
    parser.add_argument("--params", help="key=val,key=val overrides")
    parser.add_argument("--deploy", action="store_true", help="render and apply manifests")
    parser.add_argument("--dry-run", action="store_true", help="render only; don't apply")
    parser.add_argument("-v", "--verbose", action="store_true")
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_arg_parser().parse_args(argv)
    logging.basicConfig(
        level=logging.DEBUG if args.verbose else logging.INFO,
        format="%(asctime)s %(levelname)s %(message)s",
    )

    try:
        defs = ProjectDefs(args.resp, REPO_ROOT, overrides=parse_params(args.params))
        items = args.items.split(",") if args.items else None
        projects = defs.projects_for(args.workspace, items)
    except (ProjectDefError, argparse.ArgumentTypeError) as exc:
        log.error("%s", exc)
        return 2

    if not args.deploy:
        log.info("nothing to do (pass --deploy)")
        return 0

    return deploy_all(defs, projects, dry_run=args.dry_run)


if __name__ == "__main__":
    sys.exit(main())
