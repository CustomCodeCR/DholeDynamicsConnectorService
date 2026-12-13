# Batch 77: template-based Dhole quote routes

| Method | Route | Exact application role |
|---|---|---|
| POST | /api/v1/dhole/quotes | dhole.dynamics.m2m.dhole-quotes.submit |
| GET | /api/v1/dhole/quotes/links/{rateId:guid} | dhole.dynamics.m2m.dhole-quotes.view-link |

DholeDynamicsClient uses both routes. Its OAuthClientCredentialsTokenSource continues to request the configured resource /.default, not delegated scopes. The external identity provider must define and assign only the required application roles to approved client registrations per environment. Refresh cached tokens before verification. Do not grant these roles to human DholeAuth accounts. The previous generic M2M policy and the existing database connection, operation and field grants remain mandatory. The older /api/v1/quotes and /api/dynamics/quotes policies remain separate.

Staging must verify role-only and wrong-role rejection, resource grant enforcement, duplicate request behavior and read-only quote link lookup without actual production writes. No external OAuth provisioning or production deployment was executed.
