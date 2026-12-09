# SaraAgro Phase 1 Patch — API pagination + authenticated HTTP pipeline

This patch is the first implementation slice. It adds a bounded distribution-list API and centralizes bearer-token validation/refresh for the MAUI typed API clients.

## Files

Copy the contents of `SaraAgro.Api/` into the API project, preserving relative paths.
Copy the contents of `SaraAgro.Mobile/` into the MAUI project, preserving relative paths.

Existing files are complete replacements. New files are:
- `SaraAgro.Api/DTOs/Common/PagedResponse.cs`
- `SaraAgro.Mobile/Services/Api/Authentication/AuthenticatedHttpMessageHandler.cs`
- `SaraAgro.Mobile/Services/Api/MilkDistribution/PagedResponse.cs`

## What this patch changes

1. Adds `GET api/MilkDistribution/paged` with server-side filtering, `Count`, `Skip`, `Take`, stable ordering and page-size clamping (1–100).
2. Optimizes daily and monthly distribution summaries to aggregate in the database rather than loading all rows into application memory.
3. Adds `GetDistributionsPageAsync` to the mobile API service. The existing unpaged endpoint is retained for backward compatibility.
4. Centralizes access-token validation and bearer-header injection for protected typed API clients.
5. On a 401, refreshes once and retries the request at most once. Concurrent 401s do not unnecessarily rotate the refresh token repeatedly.
6. Removes direct SecureStorage token reads from the protected API service helper methods. The message handler is now the single owner of attaching access tokens.
7. Uses one Railway API base URL constant rather than leaving `ApiClient.BaseUrl` pointing to a local development address.

## Important limitation

The existing MilkDistributionPage has NOT yet been converted to CollectionView/incremental loading in this patch. It still calls the legacy unpaged `GET api/MilkDistribution` endpoint. Do not consider the mobile pagination work complete until the next UI patch changes that page to call `GetDistributionsPageAsync`, loads the next page on demand, and stops preloading all customers at page startup.

## Apply order

1. Back up both projects.
2. Copy API files first.
3. Build API: `dotnet build SaraAgro.Api.csproj`
4. Copy mobile files.
5. Build MAUI: `dotnet build SaraAgro.Mobile.csproj`
6. Test login, normal authenticated API calls, access-token expiry/refresh, logout, and a forced 401 before deploying.
7. Deploy API before distributing the updated mobile app.

No database schema change is made by this patch, so no EF migration is required.

## API test

Request:
`GET /api/MilkDistribution/paged?pageNumber=1&pageSize=20&date=2026-12-09&session=M`

Optional search:
`GET /api/MilkDistribution/paged?pageNumber=1&pageSize=20&date=2026-12-09&session=M&search=ABC`

The response includes `items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, and `hasNextPage`.

## Security notes

- Access and refresh tokens remain in platform SecureStorage.
- The authentication client is intentionally NOT registered with `AuthenticatedHttpMessageHandler`, avoiding recursive refresh calls.
- Never log bearer tokens or refresh tokens.
- The handler retries a request only once. Do not add automatic retries for distribution POST requests beyond this behavior without an idempotency strategy.
- This patch does not alter JWT signing keys, issuer/audience settings, refresh-token storage, or server-side token rotation logic.
