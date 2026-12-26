## Jak skonfigurować klienta

W zależności od tego czy uruchomiłeś serwer jako kontyner Docker czy z kodu należy skonfigurować klienta do serwera MCP

Domyślnie uruchomienie serwera jako konyner Docker będzie nasłuchiwał na porcie 8080 a z kodu na porcie 5280

Serwer HTTP wymaga klucza dostępu `MCP_API_KEY`, zobacz [jak go wygenerować](RunAsDocker.md#klucz-dostępu-mcp_api_key). Visual Studio Code zapyta o ten klucz przy pierwszym połączeniu.

### Konfiguracja dla serwera uruchomiony z Dockera (system produkcyjny) przez token KSeF

```bash
docker run -e MCP_API_KEY="tutaj twój klucz dostępu" -e KSEF_TOKEN="tutaj twój token ksef" -e KSEF_VATID="tutaj wpisz number nip" -p 127.0.0.1:8080:8080 herbat73/mcp-ksef:latest --http --use-ksef-production 
```

Uruchom klienta MCP Visual Studio Code, konfiguracja mcp.json

```json
{
   "servers": {
      "my-mcp-ksef-http": {
         "type": "http",
         "url": "http://localhost:8080/mcp",
         "headers": {
            "Authorization": "Bearer ${input:mcp-api-key}"
         }
      }
   },
   "inputs": [
      {
         "type": "promptString",
         "id": "mcp-api-key",
         "description": "MCP_API_KEY",
         "password": true
      }
   ]
}
```

### Konfiguracja dla serwera uruchomionego bezpośrednio kodu c# netcore (system produkcyjny, wymaga netcore 9 SDK)

Uruchom projekt do dowolnego środowiska np. test dla transportu HTTP strumieniowy

```bash
 dotnet run -e MCP_API_KEY='tutaj klucz dostępu' -e KSEF_TOKEN='tutaj wklej token ksef' -e KSEF_VATID='Tutaj NIP firmy' --project ./Mcp-Ksef.HybridApp -- --http --use-ksef-production 
```

Uruchom klienta MCP np. Visual Studio Code, konfiguracja mcp.json

```json
{
   "servers": {
      "my-mcp-ksef-http": {
         "type": "http",
         "url": "http://localhost:5280/mcp",
         "headers": {
            "Authorization": "Bearer ${input:mcp-api-key}"
         }
      }
   },
   "inputs": [
      {
         "type": "promptString",
         "id": "mcp-api-key",
         "description": "MCP_API_KEY",
         "password": true
      }
   ]
}
```

[Powrót do początku](../README.md)