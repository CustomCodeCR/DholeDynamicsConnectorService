import subprocess
import unittest
from unittest.mock import Mock
from check_pricing_quote_readiness import get

class ReadinessTests(unittest.TestCase):
    def response(self, status, body='{}', rc=0):
        return subprocess.CompletedProcess([], rc, body + "\n" + str(status), "")

    def test_internal_gateway_key_only_in_stdin(self):
        run = Mock(return_value=self.response(200, '{"ready":true}'))
        self.assertEqual(get("schema", "synthetic-key", "dhole", run), {"ready": True})
        args, kwargs = run.call_args
        self.assertIn("http://api-gateway:8080/api/dynamics-connector/keyed/templates/crear_oferta/schema?connectionCode=principal", args[0])
        self.assertNotIn("synthetic-key", " ".join(args[0]))
        self.assertIn("synthetic-key", kwargs["input"])

    def test_transient_retries_then_success(self):
        run = Mock(side_effect=[self.response(503), self.response(429), self.response(200)])
        sleep = Mock()
        self.assertEqual(get("write-readiness", "synthetic", "dhole", run, sleep), {})
        self.assertEqual(run.call_count, 3)
        self.assertEqual(sleep.call_count, 2)

    def test_auth_failure_not_retried_or_body_logged(self):
        run = Mock(return_value=self.response(401, '{"code":"integration_key_invalid","secret":"never-log-me"}'))
        with self.assertRaisesRegex(RuntimeError, "HTTP 401.*integration_key_invalid") as caught:
            get("schema", "synthetic", "dhole", run, Mock())
        self.assertNotIn("never-log-me", str(caught.exception))
        self.assertEqual(run.call_count, 1)

    def test_redirect_not_followed(self):
        run = Mock(return_value=self.response(302))
        with self.assertRaisesRegex(RuntimeError, "HTTP 302"):
            get("schema", "synthetic", "dhole", run, Mock())
        self.assertEqual(run.call_count, 1)

    def test_transient_exhaustion_fails_closed(self):
        run = Mock(return_value=self.response(502))
        with self.assertRaisesRegex(RuntimeError, "HTTP 502.*attempt 3/3"):
            get("write-readiness", "synthetic", "dhole", run, Mock())
        self.assertEqual(run.call_count, 3)
