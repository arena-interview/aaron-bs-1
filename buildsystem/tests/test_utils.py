from __future__ import annotations

import unittest

from buildsystem.buildsystem import parse_params
from buildsystem.utils import wait_for


class WaitForTests(unittest.TestCase):
    def test_returns_true_when_predicate_passes(self) -> None:
        calls = iter([False, False, True])
        self.assertTrue(wait_for(lambda: next(calls), timeout_s=5, interval_s=0))

    def test_returns_false_on_timeout(self) -> None:
        self.assertFalse(wait_for(lambda: False, timeout_s=0.05, interval_s=0.01))

    def test_predicate_exceptions_mean_not_ready(self) -> None:
        state = {"n": 0}

        def probe() -> bool:
            state["n"] += 1
            if state["n"] < 3:
                raise RuntimeError("not up yet")
            return True

        self.assertTrue(wait_for(probe, timeout_s=5, interval_s=0))


class ParseParamsTests(unittest.TestCase):
    def test_empty(self) -> None:
        self.assertEqual(parse_params(None), {})

    def test_pairs(self) -> None:
        self.assertEqual(parse_params("a=1, b = two"), {"a": "1", "b": "two"})

    def test_bad_entry(self) -> None:
        with self.assertRaises(Exception):
            parse_params("novalue")


if __name__ == "__main__":
    unittest.main()
