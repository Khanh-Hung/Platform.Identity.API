# Platform.Identity.API

## Quy uoc

- `[x]` = da thay frontend dang goi
- `[ ]` = chua thay frontend nao trong repo hien tai goi toi

## Authenticated

- [x] `GET /api/identity/users/me` - `Platform.MerchantUI/src/features/account/hooks/use-account.ts`
- [ ] `GET /api/identity/users/{id}`
- [ ] `POST /api/identity/users/sync`

## Admin

- [ ] `POST /api/identity/users/roles`

## Notes

- Endpoint `users/roles` yeu cau role admin.
- `Platform.MerchantUI` hien dang dung `GET /api/identity/users/me` de hydrate trang account va thong tin nguoi dung dang nhap.
