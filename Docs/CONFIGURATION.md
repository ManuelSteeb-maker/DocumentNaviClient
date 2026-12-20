# DocumentNaviClient Configuration

## Environment selection

Set `APP_CONFIG_ENV` to load `appsettings.<value>.json` after base configuration.

## HTTP configuration

```json
{
  "HttpClients": {
    "ApiClient": {
      "BaseAddress": "https://<api-host>/"
    },
    "GridDataClient": {
      "BaseAddress": "https://<api-host>/"
    }
  }
}
```

## Production authentication

The authenticated startup path requires:

- `DataProtection:KeyRingPath`
- `ConnectionStrings:Redis`
- Redis TLS and password authentication
- Keycloak issuer and client configuration
- Valid HTTPS trust

Supply these through environment variables or a secret store.

## Development authentication

`Auth:DisableAuth=true` is applied only in the Development environment. It bypasses Redis and Keycloak startup and must not be enabled in production.

## Upload and processing settings

Client upload and processing limits provide feedback but do not replace backend enforcement. Confirm the corresponding backend limits and contract behavior before deployment.
