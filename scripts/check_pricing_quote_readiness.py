"""Read-only verification through the same environment-local Gateway as Pricing."""
import json
import re
import subprocess
import sys
import time
from pathlib import Path
from prepare_pricing_quote_grants import read_value

BASE = "http://api-gateway:8080/api/dynamics-connector"
TRANSIENT_HTTP = {408, 429, 500, 502, 503, 504}
TRANSIENT_CURL = {5, 6, 7, 18, 28, 52, 55, 56}
SAFE_CODES = {
    "integration_key_invalid", "crud_key_invalid", "quote_grants_incomplete",
    "DYNAMICS_QUOTE_WRITES_READY", "Gateway.RealtimeScopeRequired",
}
KEY = re.compile(r"dkw1_[0-9a-fA-F]{32}_[A-Za-z0-9_-]{43}")

def safe_code(body):
    try:
        value = json.loads(body)
        code = value.get("code") if isinstance(value, dict) else None
        return code if isinstance(code, str) and code in SAFE_CODES else "not_reported"
    except (ValueError, TypeError):
        return "not_reported"

def get(name, key, network, run=subprocess.run, sleep=time.sleep):
    # Key is sent only over stdin to curl, never argv, stdout or error output.
    # No redirect following; the local network and endpoint are fixed.
    url = BASE + "/keyed/templates/crear_oferta/" + name + "?connectionCode=principal"
    config = 'header = "X-Dhole-Api-Key: ' + key + '"\nheader = "Accept: application/json"\n'
    command = ["docker", "run", "--rm", "-i", "--network", network, "--pull=missing",
               "curlimages/curl:8.15.0", "--config", "-", "--silent", "--show-error",
               "--connect-timeout", "5", "--max-time", "20", "--write-out", "\\n%{http_code}", url]
    for attempt in range(1, 4):
        try:
            completed = run(command, input=config, text=True, capture_output=True, timeout=35)
            body, _, raw_status = completed.stdout.rpartition("\n")
            status = int(raw_status) if re.fullmatch(r"[0-9]{3}", raw_status) else 0
            if completed.returncode == 0 and status == 200:
                result = json.loads(body)
                if not isinstance(result, dict):
                    raise ValueError("Unexpected JSON object")
                return result
            detail = f"HTTP {status:03d}; transport exit {completed.returncode}; code={safe_code(body)}"
            transient = (completed.returncode in TRANSIENT_CURL or
                         (completed.returncode == 0 and status in TRANSIENT_HTTP))
        except subprocess.TimeoutExpired:
            detail, transient = "transport timeout", True
        if transient and attempt < 3:
            print(f"::warning::Pricing QUO {name}: {detail}; retry {attempt}/2.")
            sleep(2 * attempt)
            continue
        raise RuntimeError(f"Pricing QUO {name}: {detail}; attempt {attempt}/3")
    raise AssertionError("Unreachable")

def main():
    path, target = Path(sys.argv[1]), sys.argv[2]
    network = {"production": "dhole", "staging": "dhole-staging"}[target]
    key = read_value(path, "DynamicsQuoteSync__ApiKey")
    if read_value(path, "DynamicsQuoteSync__Enabled").lower() in ("false", "0"):
        raise ValueError("Pricing quote synchronization disabled by host")
    if not key:
        if target == "staging":
            print("::warning::Staging Pricing key not configured; authenticated QUO readiness unverified.")
            return
        raise ValueError("Pricing key missing")
    if not KEY.fullmatch(key):
        raise ValueError("Invalid Pricing key format")
    schema = get("schema", key, network)
    if (schema.get("name"), schema.get("entityName"), schema.get("connectionCode")) != (
            "crear_oferta", "quote", "principal"):
        raise ValueError("Unexpected template schema")
    result = get("write-readiness", key, network)
    if target == "production" and (result.get("ready") is not True or
                                   result.get("code") != "DYNAMICS_QUOTE_WRITES_READY"):
        code = result.get("code")
        safe = code if isinstance(code, str) and code in SAFE_CODES else "not_reported"
        raise RuntimeError("Production quote write readiness remains blocked; code=" + safe)
    if target == "staging" and result.get("ready") is not True:
        print("::warning::Staging key authenticated, but quote writes are not ready.")
    else:
        print("Pricing quote write readiness verified via internal Gateway; no Dataverse write attempted.")

if __name__ == "__main__":
    try:
        main()
    except RuntimeError as error:
        # RuntimeError messages above contain only fixed stages/status/allowlisted codes.
        print("::error::" + str(error), file=sys.stderr)
        sys.exit(1)
    except Exception as error:
        print("::error::Pricing QUO readiness verification failed (" + type(error).__name__ + ").",
              file=sys.stderr)
        sys.exit(1)
