# M2M endpoint application roles — batch 73

This is a breaking, unpublished candidate. All runtime bearer requests must have the exact Entra/OAuth application role for the route, in addition to the existing machine identity policy and existing operation roles, client grants, connection/entity/field controls, quotas and write safety rules. Assign roles only to registered application service principals; never to human roles in DholeAuth. Legacy aliases have distinct roles. Existing API-key and admin routes are unchanged.

| Method | Route | Application role |
| --- | --- | --- |
| POST | `/api/v1/quotes` | `dhole.dynamics.m2m.quotes.create` |
| GET | `/api/v1/quotes/links/{dholeRateId:guid}` | `dhole.dynamics.m2m.quotes.view-link` |
| GET | `/api/v1/quotes/{id:guid}` | `dhole.dynamics.m2m.quotes.view` |
| POST | `/api/dynamics/quotes` | `dhole.dynamics.m2m.legacy-quotes.create` |
| GET | `/api/dynamics/quotes/links/{dholeRateId:guid}` | `dhole.dynamics.m2m.legacy-quotes.view-link` |
| GET | `/api/dynamics/quotes/{id:guid}` | `dhole.dynamics.m2m.legacy-quotes.view` |
| GET | `/api/v1/records/{entity}/{id:guid}` | `dhole.dynamics.m2m.records.view-detail` |
| POST | `/api/v1/records/{entity}/by-key` | `dhole.dynamics.m2m.records.view-by-key` |
| POST | `/api/v1/records/{entity}/search` | `dhole.dynamics.m2m.records.search` |
| POST | `/api/v1/saved-queries/{name}/execute` | `dhole.dynamics.m2m.saved-queries.execute` |
| POST | `/api/v1/records/{entity}` | `dhole.dynamics.m2m.records.create` |
| PATCH | `/api/v1/records/{entity}/{id:guid}` | `dhole.dynamics.m2m.records.edit` |
| DELETE | `/api/v1/records/{entity}/{id:guid}` | `dhole.dynamics.m2m.records.delete` |
| PUT | `/api/v1/records/{entity}/by-key` | `dhole.dynamics.m2m.records.upsert` |
| POST | `/api/v1/records/batch` | `dhole.dynamics.m2m.records.batch` |
| GET | `/api/v1/write-operations/{id:guid}` | `dhole.dynamics.m2m.write-operations.view-own` |
| GET | `/api/v1/sync/{entity}/changes` | `dhole.dynamics.m2m.sync.view-changes` |
| POST | `/api/v1/templates/{name}/execute` | `dhole.dynamics.m2m.templates.execute` |

## Rollout prerequisite

Inventory actual service principals and consumers, create application-only roles in the trusted OAuth resource, and assign only the required route roles. Preserve the existing `dynamics.quotes.*` and `dynamics.records.*` operation roles and database grants as applicable. Batch writes and template execution still require their underlying operation and resource authorizations. Refresh tokens and verify each consumer against staging, including legacy aliases, read/write revocation, quotas and ownership. Do not deploy before successful coordinated validation. No OAuth provider configuration was changed by this code.
