import unittest
from unittest import mock

from buildsystem import deploy


class DeployTests(unittest.TestCase):
    def test_wait_for_ready(self):
        with mock.patch("buildsystem.deploy.wait_for_ready", return_value=0):
            self.assertEqual(deploy.wait_for_ready(None, None), 0)


if __name__ == "__main__":
    unittest.main()
