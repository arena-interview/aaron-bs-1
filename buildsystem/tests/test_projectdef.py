from __future__ import annotations

import unittest
from pathlib import Path

from buildsystem.projectdef import ProjectDefError, ProjectDefs

REPO_ROOT = Path(__file__).resolve().parents[2]
DEV_RESP = REPO_ROOT / "buildconfig" / "dev" / "resp.yaml"


class ProjectDefsTests(unittest.TestCase):
    defs: ProjectDefs

    @classmethod
    def setUpClass(cls) -> None:
        cls.defs = ProjectDefs(DEV_RESP, REPO_ROOT, overrides={"USERNAME": "tester"})

    def test_resp_params_override_defaults(self) -> None:
        self.assertEqual(self.defs.get_param("loglevel"), "Debug")

    def test_nested_substitution(self) -> None:
        self.assertEqual(self.defs.cluster_name, "tester-dev")

    def test_substitute_text(self) -> None:
        self.assertEqual(
            self.defs.substitute("$(registry)/matchmaker"),
            "registry.mystic.example/matchmaker",
        )

    def test_missing_param_raises(self) -> None:
        with self.assertRaises(ProjectDefError):
            self.defs.get_param("does_not_exist")

    def test_missing_param_default(self) -> None:
        self.assertEqual(self.defs.get_param("does_not_exist", default="x"), "x")

    def test_workspace_order(self) -> None:
        names = [p.name for p in self.defs.projects_for("game")]
        self.assertEqual(names, ["playerprofile", "matchmaker"])

    def test_items_filter(self) -> None:
        names = [p.name for p in self.defs.projects_for("game", ["matchmaker"])]
        self.assertEqual(names, ["matchmaker"])

    def test_unknown_item_raises(self) -> None:
        with self.assertRaises(ProjectDefError):
            self.defs.projects_for("game", ["nope"])


if __name__ == "__main__":
    unittest.main()
