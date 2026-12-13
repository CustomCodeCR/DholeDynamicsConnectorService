# Batch 75 — API key endpoint grants (breaking candidate)

All eleven keyed HTTP routes now require an explicit key UUID grant for their exact capability. This is an additional route gate, not authentication; the existing DB secret hash, expiry, quota, active revision and grants remain authoritative. No wildcard or human role is accepted. No existing key is automatically granted access. Provision before coordinated staging, including key rotation, and remove old UUID entries after revocation. UUIDs are identifiers, not secrets; never configure the full token here.

| Capability | Route |
|---|---|
| dhole.dynamics.apikey.saved-queries.execute | `/api/v1/keyed/saved-queries/{name}/execute` |
| dhole.dynamics.apikey.templates.execute | `/api/v1/keyed/templates/{name}/execute` |
| dhole.dynamics.apikey.templates.view-schema | `/api/v1/keyed/templates/{name}/schema` |
| dhole.dynamics.apikey.quotes.execute-with-total | `/api/v1/keyed/templates/crear_oferta/execute-with-total` |
| dhole.dynamics.apikey.quotes.execute-with-lines | `/api/v1/keyed/templates/crear_oferta/execute-with-lines` |
| dhole.dynamics.apikey.quotes.view-write-readiness | `/api/v1/keyed/templates/crear_oferta/write-readiness` |
| dhole.dynamics.apikey.quotes.view-write-result | `/api/v1/keyed/templates/crear_oferta/write-result` |
| dhole.dynamics.apikey.quotes.resolve-currency | `/api/v1/keyed/templates/crear_oferta/resolve-currency` |
| dhole.dynamics.apikey.quotes.view-recovery-eligibility | `/api/v1/keyed/templates/crear_oferta/recovery-eligibility` |
| dhole.dynamics.apikey.quotes.validate-lookups | `/api/v1/keyed/templates/crear_oferta/validate-lookups` |
| dhole.dynamics.apikey.quotes.view-legacy-link-status | `/api/v1/keyed/templates/crear_oferta/legacy-link-status` |

Use trusted environment-specific configuration arrays (or the corresponding environment variables), e.g. `ApiKeyEndpointGrants__dhole.dynamics.apikey.quotes.view-write-readiness__0` is the UUID of the explicitly approved key. Each array entry must use the D UUID format. Missing or invalid entries deny access. No secret is committed. Environment variables with dots can be supplied by the container configuration rather than shell export. Configuration changes must be applied to each running replica; environment changes require restart. The key management UI does not yet manage these route grants.

Before promotion: inventory existing keys and actual consumers (especially Pricing and generic integrations); approve each route grant independently, confirm secret validation and denial for a valid key without the grant, quota behavior and mixed case route aliases, run full CI, staging, realtime and ensure OAuth app roles from batch 73 are provisioned. Do not merge or deploy production until the coordinated release is approved.

For both checked-in Compose files, supply `DYNAMICS_API_KEY_ENDPOINT_GRANTS_JSON` as a single JSON object mapping exact capability strings to arrays of key UUIDs, for example `{"dhole.dynamics.apikey.quotes.view-write-readiness":["00000000-0000-0000-0000-000000000001"]}` (illustrative UUID only). Nonempty JSON is authoritative over configuration arrays; malformed JSON denies access. An empty value permits only explicitly configured arrays, otherwise denies. Verify the actual Gateway-managed deployment propagates this variable before staging.
