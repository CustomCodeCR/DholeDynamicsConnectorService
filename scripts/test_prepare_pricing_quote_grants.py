import json
import tempfile
import unittest
from pathlib import Path
from prepare_pricing_quote_grants import build_grants, PREFIX, QUOTE_CAPABILITIES

KEY_ID = "12345678-1234-4234-8234-123456789abc"
OTHER = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"
KEY = "dkw1_" + KEY_ID.replace("-", "") + "_" + "x" * 43

class GrantTests(unittest.TestCase):
    def grants(self, text):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / ".env"
            p.write_text(text)
            return build_grants(p)

    def test_exact_capabilities_preserve_existing_grants(self):
        raw = json.dumps({PREFIX + "templates.execute": [OTHER],
                          PREFIX + "quotes.view-write-readiness": [OTHER, KEY_ID]})
        result = self.grants("DynamicsQuoteSync__ApiKey=" + KEY + "\n"
                             "DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON='" + raw + "'\n")
        self.assertEqual(result[PREFIX + "templates.execute"], [OTHER])
        self.assertEqual(result[PREFIX + "quotes.view-write-readiness"], [OTHER, KEY_ID])
        self.assertEqual({s for s, v in result.items() if KEY_ID in v},
                         {PREFIX + s for s in QUOTE_CAPABILITIES})
        self.assertNotIn(KEY, json.dumps(result))

    def test_disabled_or_missing_key_does_not_grant(self):
        self.assertEqual(self.grants("DynamicsQuoteSync__Enabled=false\nDynamicsQuoteSync__ApiKey=" + KEY), {})
        self.assertEqual(self.grants(""), {})

    def test_invalid_and_duplicate_inputs_fail(self):
        for text in ("DynamicsQuoteSync__ApiKey=bad",
                     "DynamicsQuoteSync__ApiKey=" + KEY + "\nDynamicsQuoteSync__ApiKey=" + KEY,
                     "DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON={broken}",
                     'DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON={"x":["*"]}'):
            with self.subTest(text=text), self.assertRaises(ValueError):
                self.grants(text)

if __name__ == "__main__":
    unittest.main()
