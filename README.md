# Platform.Identity.API

## Kafka config

- Local development defaults live in `appsettings.Development.json`.
- Base schema stays in `appsettings.json` with empty values only.
- Deploy/runtime values come from `Platform.IaC/docker-compose.yml` and environment variables.
- Kafka consumer offset reset is configured through `Kafka:ConsumerAutoOffsetReset` or `Kafka__ConsumerAutoOffsetReset`.
- Keycloak registration ingest uses `Messaging:KeycloakUserRegistered`.
- Downstream identity projection fan-out uses `Messaging:IdentityUserSynced`.
- E2E runbook lives at `Platform.IaC/KEYCLOAK_IDENTITY_WALLET_E2E.md`.

## Authenticated

- [x] `GET /api/identity/users/me` - `Platform.MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `GET /api/identity/users/{id}` - `Platform.MerchantUI/src/features/store/queries/store-manage-queries.ts`, `Platform.MerchantUI/src/features/account/screens/AccountScreen.tsx`, `Platform.AdminUI/src/features/users/api/usersApi.ts`
- [x] `POST /api/identity/users/sync` - `Platform.MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `GET /api/identity/users/me/images/{type}` - `Platform.MerchantUI/src/features/account/hooks/use-account.ts`, `Platform.MerchantUI/src/shared/components/shell/header.tsx`
- [x] `PUT /api/identity/users/me/images/{type}` - `Platform.MerchantUI/src/features/account/screens/ProfileScreen.tsx`
- [x] `GET /api/identity/users/me/profile` - `Platform.MerchantUI/src/features/account/hooks/use-account.ts`
- [x] `PUT /api/identity/users/me/profile` - `Platform.MerchantUI/src/features/account/screens/ProfileScreen.tsx`
- [x] `GET /api/identity/users/lookup` - `Platform.MerchantUI/src/features/store/queries/store-manage-queries.ts`
- [x] `GET /api/identity/users/{id}/images/{type}` - `Platform.MerchantUI/src/features/store/queries/store-manage-queries.ts`


## Admin

- [x] `GET /api/identity/users` - `Platform.AdminUI/src/features/users/api/usersApi.ts`
- [x] `POST /api/identity/users/roles` - `Platform.AdminUI/src/features/users/api/usersApi.ts`
