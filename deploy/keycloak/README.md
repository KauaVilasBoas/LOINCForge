# Keycloak realm (local development only)

`loincforge-realm.json` is imported by the AppHost on every start. Keycloak runs at `http://localhost:8180`, a fixed
port, and `KC_HOSTNAME` pins the token issuer to `http://localhost:8180/realms/loincforge` whatever host name a client
uses (`127.0.0.1` included). The port listens only on the loopback interface (127.0.0.1 and ::1), since the demo
password below is public. Keycloak has no data volume, so the file is the whole state: edit it and restart the
AppHost. The admin console login is `admin` with the `keycloak-password` parameter, generated on the first run and kept
in the AppHost user secrets (the Aspire dashboard shows it on the Keycloak resource).

## Tenants

The ids are fixed so the core can seed the same tenants.

| Tenant | `tenant_id` |
|---|---|
| Demo Central Lab | `11111111-1111-4111-8111-111111111111` |
| Demo Lab Network | `22222222-2222-4222-8222-222222222222` |

## Demo users

Every demo user's password is `local-demo-only`. It is fake and works only against this local realm; never reuse this
realm or its users anywhere else.

| Username | User id (`sub`) | Tenant | Intended role in the core |
|---|---|---|---|
| `central.owner` | `11111111-0000-4000-8000-000000000001` | Demo Central Lab | Owner |
| `central.mapper` | `11111111-0000-4000-8000-000000000002` | Demo Central Lab | Mapper |
| `network.owner` | `22222222-0000-4000-8000-000000000001` | Demo Lab Network | Owner |
| `network.viewer` | `22222222-0000-4000-8000-000000000002` | Demo Lab Network | Viewer |

Keycloak only authenticates: the realm has no LOINCForge roles. The roles (Owner, Mapper, Viewer) live in the core,
which finds each user by `sub`; the user ids are fixed so `sub` stays the same across imports.

`tenant_id` is a user-profile attribute that only admins can view or edit; when set, it must be a lowercase UUID (the
profile rejects anything else). A user without one gets tokens without the claim, which the core will reject (#10).
A user who tries to change it through the account API gets `error-user-attribute-read-only`.
The demo users are imported with no realm role at all, so they cannot open the account console either. The core takes
the tenant only from this claim of a validated token (ADR 003).

## Clients

- `loincforge-api`: the API's audience. No login flow is enabled.
- `loincforge-dev`: public client with only the password grant, for manual testing with curl. Its access tokens carry
  `aud: loincforge-api` and `tenant_id`.

The web app's client (authorization code with PKCE) comes with the web app skeleton (#24), which knows its redirect
URIs.

```sh
curl -s http://localhost:8180/realms/loincforge/protocol/openid-connect/token \
  -d grant_type=password -d client_id=loincforge-dev \
  -d username=central.owner -d password=local-demo-only
```

## Reset

Nothing to delete: restart the AppHost and the realm is imported again from the file. Clearing the AppHost user
secrets gives the admin a new password on the next start.
