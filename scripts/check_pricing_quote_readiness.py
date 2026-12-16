"""Read-only verification of the exact canonical Pricing key; no POST is made."""
import json
import sys
import urllib.request
from pathlib import Path
from prepare_pricing_quote_grants import read_value

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None

def main():
    path, target = Path(sys.argv[1]), sys.argv[2]
    key = read_value(path, "DynamicsQuoteSync__ApiKey")
    if read_value(path, "DynamicsQuoteSync__Enabled").lower() in ("false", "0"):
        raise ValueError("Pricing quote synchronization disabled by host")
    if not key:
        if target == "staging":
            print("::warning::Staging Pricing key not configured; authenticated QUO readiness unverified.")
            return
        raise ValueError("Pricing key missing")
    base = {"production": "https://api.logisticacastrofallas.com",
            "staging": "https://dhole-api.customcodecr.com"}[target]
    endpoint = base + "/api/dynamics-connector/keyed/templates/crear_oferta/"
    opener = urllib.request.build_opener(NoRedirect())
    def get(name):
        req = urllib.request.Request(endpoint + name + "?connectionCode=principal",
                                     headers={"X-Dhole-Api-Key": key, "Accept": "application/json"})
        with opener.open(req, timeout=25) as res:
            return json.load(res)
    schema = get("schema")
    if (schema.get("name"), schema.get("entityName"), schema.get("connectionCode")) != (
            "crear_oferta", "quote", "principal"):
        raise ValueError("Unexpected template schema")
    result = get("write-readiness")
    if target == "production" and (result.get("ready") is not True or
                                   result.get("code") != "DYNAMICS_QUOTE_WRITES_READY"):
        raise ValueError("Production quote write readiness remains blocked")
    if target == "staging" and result.get("ready") is not True:
        print("::warning::Staging key authenticated, but quote writes are not ready.")
    else:
        print("Pricing quote write readiness verified; no Dataverse write attempted.")

if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        # HTTP error bodies and request headers can include protected information.
        print("::error::Pricing QUO readiness verification failed (" + type(error).__name__ + ").",
              file=sys.stderr)
        sys.exit(1)
