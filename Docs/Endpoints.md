## Punkty (endpoints) dostępu serwera

Wszystkie punkty oprócz `/health` wymagają nagłówka `Authorization: Bearer <klucz>` z [kluczem dostępu](RunAsDocker.md#klucz-dostępu-mcp_api_key).

- /info - endpoint informacyjny, powinien zwrócić jak

`
{"name":"MCP KSeF","version":"1.0.0","transport":"streamable-http","endpoints":{"mcp":"/mcp","health":"/health"},"description":"MCP server for connecting KSeF repository"}
`
- /health - sprawdzanie stanu serwera MCP (bez klucza), powinien zwrócić jak

`
{"status":"healthy","timestamp":"2026-02-02T16:23:48.6937149Z"}
`

- /mcp - właściwy endpoint dla komend MCP 

- /swagger.json - definicja swagger 2.0

- /openapi.json - definicja OpenApi 3.0

### Kody błędów

| Kod | Przyczyna | Co zrobić |
|-----|-----------|-----------|
| 400 | Nazwa hosta spoza listy `AllowedHosts` (kod 400 może też oznaczać błędne żądanie MCP) | Połącz się przez `localhost` lub [dodaj nazwę do `AllowedHosts`](RunAsDocker.md#dostęp-z-innych-komputerów) |
| 401 | Brak klucza dostępu lub błędny klucz | Sprawdź nagłówek `Authorization` w konfiguracji klienta |
| 403 | Żądanie ze strony internetowej (nagłówek `Origin`) spoza listy `AllowedHosts` | Dodaj nazwę tej strony do `AllowedHosts`, jeśli jej ufasz |

[Powrót do początku](../README.md)