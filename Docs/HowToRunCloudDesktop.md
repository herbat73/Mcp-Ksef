## Jak skonfigurować klienta Cloud Desktop

1. Zainstaluj Cloud Deskop [Cloud Desktop](https://claude.com/download)

2. Uruchom klienta Cloud Desktop, zaloguj się i przejdź do ustawień (Settings).

![Cloud Desktop](../Images/CloudDesktopSettings.png)

3. Kliknij na ustawienia dewelopera (Developer)

![Cloud Desktop](../Images/CloudDesktopSettingsEditConfig.png)

4. Przygotuj [klucz dostępu `MCP_API_KEY`](RunAsDocker.md#klucz-dostępu-mcp_api_key), z którym uruchomiłeś serwer, i wpisz go w `AUTH_HEADER` po słowie `Bearer`. Plik będzie zawierał klucz, więc go nie udostępniaj.

   Następnie zmień plik konfiguracji claude_desktop_config.json zakładając ze uruchomiłeś MCP na porcie 5280 na

```json
{
  "mcpServers": {
    "my-server": {
      "command": "npx",
      "args": [
        "mcp-remote",
        "http://localhost:5280/mcp",
        "--header",
        "Authorization:${AUTH_HEADER}"
      ],
      "env": {
        "AUTH_HEADER": "Bearer tutaj_twój_MCP_API_KEY"
      }
    }
  }
}
```

lub jako Docker na 8080 zmieniając wartość na

```json
{
  "mcpServers": {
    "my-server": {
      "command": "npx",
      "args": [
        "mcp-remote",
        "http://localhost:8080/mcp",
        "--header",
        "Authorization:${AUTH_HEADER}"
      ],
      "env": {
        "AUTH_HEADER": "Bearer tutaj_twój_MCP_API_KEY"
      }
    }
  }
}
```


5. Zamknij (exit) Cloud Desktop i uruchom ponownie.

6. Po ponowym uruchomienu Cloud Desktop powinen mieć możliwość współpracy z MCP i KsEF.

Wpisz np. 

`
Pobierz faktury z podanego okresu od 2026.01.01 do 2026.02.01
`

![Cloud Desktop](../Images/CloudDesktop_Pobierz_Faktury.png)

Cloud powinien pobrać faktury.

Zawuważ, źe Cloud Desktop trzyma kontekst i możes dalej danymi faktur robić co chcesz np.

`
Podsumuj faktury za podany okres
`

![Cloud Desktop](../Images/CloudDesktop_Podsumuj_Faktury.png)

[Powrót do początku](../README.md)