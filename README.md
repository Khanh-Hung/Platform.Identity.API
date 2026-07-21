# Identity.API

## Kafka config

- Local development defaults live in `appsettings.Development.json`.
- Base schema stays in `appsettings.json` with empty values only.
- Deploy/runtime values come from `IaC/docker-compose.yml` and environment variables.
- Kafka consumer offset reset is configured through `Kafka:ConsumerAutoOffsetReset` or `Kafka__ConsumerAutoOffsetReset`.
- Keycloak registration ingest uses `Messaging:KeycloakUserRegistered`.
- Downstream identity projection fan-out uses `Messaging:IdentityUserSynced`.
- E2E runbook lives at `IaC/KEYCLOAK_IDENTITY_WALLET_E2E.md`.

## Authenticated

- [x] `GET /api/identity/users/me` - `MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `GET /api/identity/users/{id}` - `MerchantUI/src/features/store/queries/store-manage-queries.ts`, `MerchantUI/src/features/account/screens/AccountScreen.tsx`, `AdminUI/src/features/users/api/usersApi.ts`
- [x] `POST /api/identity/users/sync` - `MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `GET /api/identity/users/me/images/{type}` - `MerchantUI/src/features/account/hooks/use-account.ts`, `MerchantUI/src/shared/components/shell/header.tsx`
- [x] `PUT /api/identity/users/me/images/{type}` - `MerchantUI/src/features/account/screens/ProfileScreen.tsx`
- [x] `GET /api/identity/users/me/profile` - `MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `PUT /api/identity/users/me/profile` - `MerchantUI/src/features/account/screens/ProfileScreen.tsx`
- [x] `GET /api/identity/users/lookup` - `MerchantUI/src/features/store/queries/store-manage-queries.ts`
- [x] `GET /api/identity/users/{id}/images/{type}` - `MerchantUI/src/features/store/queries/store-manage-queries.ts`


## Admin

- [x] `GET /api/identity/users` - `AdminUI/src/features/users/api/usersApi.ts`
- [x] `POST /api/identity/users/roles` - `AdminUI/src/features/users/api/usersApi.ts`
