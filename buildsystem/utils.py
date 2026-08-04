"""Shared helpers for the buildsystem.

Anything that shells out or polls should go through these helpers so that
logging, timeouts, and error handling stay consistent across modules.
"""

from __future__ import annotations

import logging
import subprocess
import time
from typing import Callable, Sequence

log = logging.getLogger("buildsystem")


def run_cmd(
    args: Sequence[str],
    check: bool = True,
    capture: bool = True,
) -> subprocess.CompletedProcess[str]:
    """Run a command without a shell.

    Raises subprocess.CalledProcessError when ``check`` is set and the command
    exits non-zero.
    """
    log.debug("running: %s", " ".join(args))
    return subprocess.run(list(args), check=check, capture_output=capture, text=True)


def wait_for(
    predicate: Callable[[], bool],
    timeout_s: float,
    interval_s: float = 2.0,
    description: str = "condition",
) -> bool:
    """Poll ``predicate`` until it returns True or ``timeout_s`` elapses.

    Exceptions raised by the predicate are treated as "not ready yet" and
    logged at debug level. Returns True on success, False on timeout.
    """
    deadline = time.monotonic() + timeout_s
    while True:
        try:
            if predicate():
                return True
        except Exception as exc:  # noqa: BLE001 - a failing probe just means "not ready"
            log.debug("probe for %s raised %s", description, exc)

        if time.monotonic() >= deadline:
            log.warning("timed out after %.0fs waiting for %s", timeout_s, description)
            return False
        time.sleep(interval_s)
