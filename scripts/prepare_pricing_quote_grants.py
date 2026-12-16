"""Propagate only the designated Pricing integration's existing QUO capabilities.

The connector still validates the full secret hash, enabled client, expiry,
active template version, field grants, quota, write approval and idempotency.
Never emit the secret, mutate the key database, or grant generic CRUD.
"""
import json
import re
import sys
import uuid
from pathlib import Path

QUOTE_CAPABILITIES = (
    "templates.view-schema",
    "quotes.view-write-readiness",
    "quotes.resolve-currency",
    "quotes.execute-with-total",
    "quotes.view-write-result",
    "quotes.view-recovery-eligibility",
    "quotes.validate-lookups",
    "quotes.view-legacy-link-status",
)
PREFIX = "dhole.dynamics.apikey."

def read_value(path, name):
    matches = [line.split("=", 1)[1].strip() for line in path.read_text().splitlines()
               if line.startswith(name + "=")]
    if len(matches) > 1:
        raise ValueError("Duplicate environment entry: " + name)
    value = matches[0] if matches else ""
    if len(value) >= 2 and value[0] == value[-1] and value[0] in "'\"":
        value = value[1:-1]
    return value

def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("Duplicate endpoint grant scope")
        result[key] = value
    return result

def build_grants(path):
    raw = read_value(path, "DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON")
    grants = json.loads(raw, object_pairs_hook=unique_object) if raw else {}
    if not isinstance(grants, dict):
        raise ValueError("Invalid endpoint grant object")
    for scope, entries in grants.items():
        if not isinstance(entries, list) or any(
                not isinstance(v, str) or str(uuid.UUID(v)) != v.lower() for v in entries):
            raise ValueError("Invalid endpoint grant list")
    enabled = read_value(path, "DynamicsQuoteSync__Enabled").lower()
    key = read_value(path, "DynamicsQuoteSync__ApiKey")
    if enabled not in ("false", "0") and key:
        match = re.fullmatch(r"dkw1_([0-9a-fA-F]{32})_[A-Za-z0-9_-]{43}", key)
        if not match:
            raise ValueError("Invalid Pricing key format")
        key_id = str(uuid.UUID(hex=match.group(1)))
        if uuid.UUID(key_id).int == 0:
            raise ValueError("Invalid Pricing key identifier")
        for capability in QUOTE_CAPABILITIES:
            entries = grants.setdefault(PREFIX + capability, [])
            if key_id not in [entry.lower() for entry in entries]:
                entries.append(key_id)
    return grants

if __name__ == "__main__":
    try:
        grants = build_grants(Path(sys.argv[1]))
        print(json.dumps(grants, separators=(",", ":")))
    except (OSError, ValueError, IndexError):
        print("Invalid Dynamics endpoint grants or Pricing credential configuration; values not logged.",
              file=sys.stderr)
        sys.exit(1)
