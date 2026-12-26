## Uruchomienie jako Docker

Wymaga wcześniejsz instalacji [Docker](https://www.docker.com/) na komputerze na którym ma działać serwer MCP.

1. Image Docker jest gotowy do ściągnięcia i instalacji w publiczny repozytorium Docker Hub jako [herbat73/mcp-ksef](https://hub.docker.com/repository/docker/herbat73/mcp-ksef/)

2. Uruchomienie

**Przykładowe komendy**

- system testowy KSeF

```bash
docker run -e MCP_API_KEY="tutaj twój klucz dostępu" -e KSEF_TOKEN="tutaj twój token ksef" -e KSEF_VATID="tutaj wpisz number nip" -p 127.0.0.1:8080:8080 herbat73/mcp-ksef:latest --http
```
- system produkcyjny KSeF

```bash
docker run -e MCP_API_KEY="tutaj twój klucz dostępu" -e KSEF_TOKEN="tutaj twój token ksef" -e KSEF_VATID="tutaj wpisz number nip" -p 127.0.0.1:8080:8080 herbat73/mcp-ksef:latest --http --use-ksef-production 
```

### Parametry

- `MCP_API_KEY`: - klucz dostępu do serwera MCP, wymagany w trybie `--http`, zobacz [Klucz dostępu](#klucz-dostępu-mcp_api_key)
- `AllowedHosts`: - nazwy hostów, pod którymi serwer przyjmuje żądania HTTP (domyślnie `localhost;127.0.0.1;[::1]`), zobacz [Dostęp z innych komputerów](#dostęp-z-innych-komputerów)
- `KSEF_VATID`: - NIP firmy dla której chcesz użyć systemu KsEF
- `KSEF_CERTIFICATE_FILE`: - ścieżka do certyfikatu KSeF
- `KSEF_PRIVATE_KEY_FILE`: - ścieżka do klucz prywatnego wygenerowanego w systemie KSeF
- `KSEF_PRIVATE_KEY_PASSWORD`: - hasło do klucza prywatnego podanego do generacji klucza prywatnego w KSeF
  lub
- `KSEF_TOKEN`: - token KSeF wygenerowany w systemie KsEF (dla wybranego systemu Test lub Produkcja).

**Przełączniki**

**--http** - tryb transportowy http

**--use-ksef-production** - tryb produkcujny systemu KsEF (bez przełącznika podłącza się do systemu testowego KSeF)

## Klucz dostępu MCP_API_KEY

W trybie `--http` serwer udostępnia faktury Twojej firmy, dlatego wymaga klucza dostępu i bez niego się nie uruchomi. Klucz musi mieć co najmniej 32 znaki i składać się z drukowalnych znaków ASCII bez spacji, wygeneruj go np. tak:

```bash
openssl rand -hex 32
```

lub w PowerShell:

```powershell
[guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
```

Klient MCP musi wysyłać klucz w nagłówku `Authorization: Bearer <klucz>`, zobacz [konfigurację klienta](HowToRun.md).

Dla docker-compose zapisz klucz w pliku `.env` obok pliku compose (plik jest ignorowany przez git):

```bash
MCP_API_KEY=tutaj_wygenerowany_klucz
```

Sprawdź, czy klucz działa (powinien wrócić JSON z nazwą serwera):

```bash
curl -H "Authorization: Bearer tutaj_wygenerowany_klucz" http://localhost:8080/info
```

W PowerShell użyj `curl.exe` zamiast `curl`. Znaczenie kodów błędów opisują [Punkty dostępu](Endpoints.md#kody-błędów).

### Dostęp z innych komputerów

Przykłady publikują port tylko na `127.0.0.1`, więc serwer jest dostępny wyłącznie z tego komputera. Zapis `-p 8080:8080` otworzyłby go dla całej sieci, a klucz i faktury byłyby przesyłane bez szyfrowania. Jeśli potrzebujesz dostępu zdalnego, postaw przed serwerem reverse proxy z HTTPS.

Serwer przyjmuje tylko żądania z nagłówkiem `Host` równym `localhost`, `127.0.0.1` lub `[::1]`; inne dostają odpowiedź 400. Jeśli reverse proxy albo inny kontener łączy się z serwerem pod inną nazwą, dodaj ją do zmiennej `AllowedHosts` w sekcji `environment` pliku compose:

```yaml
      - AllowedHosts=localhost;127.0.0.1;[::1];mcp.mojafirma.pl
```

lub w `docker run`:

```bash
-e AllowedHosts="localhost;127.0.0.1;[::1];mcp.mojafirma.pl"
```

Podaj same nazwy, bez portu i `https://`. Ta sama lista decyduje, z jakich stron internetowych (nagłówek `Origin`) serwer przyjmuje żądania.

### Aktualizacja z wersji bez klucza

Wcześniejsze wersje w trybie `--http` nie wymagały klucza. Po aktualizacji:

1. Wygeneruj klucz i ustaw `MCP_API_KEY`, bez niego serwer się nie uruchomi.
2. Dodaj nagłówek `Authorization` w konfiguracji klienta: [Visual Studio Code](HowToRun.md) lub [Claude Desktop](HowToRunCloudDesktop.md).
3. Zmień publikowanie portu z `8080:8080` na `127.0.0.1:8080:8080`.
4. Jeśli łączysz się pod nazwą inną niż `localhost`, ustaw `AllowedHosts`.

Starszy obraz Docker ignoruje `MCP_API_KEY` i działa bez zabezpieczenia, dlatego najpierw pobierz nowy: `docker pull herbat73/mcp-ksef:latest`. Żądanie do `/info` bez klucza powinno zwrócić 401.

Jeśli port starszej wersji był dostępny z sieci, faktury mógł odczytać każdy, kto miał do niego dostęp.

## Uruchomienie z docker-compose

Przykładowy plik jest tutaj [compose.yaml](../compose.yaml)

```bash
services:
  mcpksef:
    image: herbat73/mcp-ksef:latest
    container_name: mcp-ksef-container
    ports:
      - "127.0.0.1:8080:8080"
    command: --http --use-ksef-production
    environment:
      - MCP_API_KEY=${MCP_API_KEY:?Ustaw MCP_API_KEY w pliku .env}
      - KSEF_TOKEN=Tutaj_Wklej_Token_KSeF
      - KSEF_VATID=Tutaj_Wpisz_Numer_Vat_Swojej_firmy
```

aby go uruchomić ustaw MCP_API_KEY w pliku `.env`, zmień parametry KSEF_TOKEN oraz KSEF_VATID a następnie wpisz komendę 

```bash
docker-compose -f compose.yaml up -d
```

## Uruchomienie z docker-compose z certyfikatem KSeF

Przykładowy plik jest tutaj [compose_with_cert.yaml](../compose_with_cert.yaml)

```bash
services:
  mcpksef:
    image: herbat73/mcp-ksef:latest
    container_name: mcp-ksef-container
    volumes:
      - "C:/Users/aadam/Projects/Certs:/etc/certs:ro"
    ports:
      - "127.0.0.1:8080:8080"
    command: --http --use-ksef-production
    environment:
      - MCP_API_KEY=${MCP_API_KEY:?Ustaw MCP_API_KEY w pliku .env}
      - KSEF_CERTIFICATE_FILE=/etc/certs/Cert3.crt
      - KSEF_PRIVATE_KEY_FILE=/etc/certs/Cert3.key
      - KSEF_PRIVATE_KEY_PASSWORD=Tutaj_haslo_do_klucza_prywatnego
      - KSEF_VATID=Tutaj_Wpisz_Numer_Vat_Swojej_firmy
```

Gdzie w tym przypadku

- C:/Users/aadam/Projects/Certs to miejsce gdzie znajdują się certyfikat KSeF i klucz prywatny na komputerze.
- Cert3.crt - to nazwa pliku certyfikatu jaki został pobrany z KSeF
- Cert3.key - to nazwa pliku klucza prywatnego jaki został użyty do generowania certyfikatu

Ustaw MCP_API_KEY w pliku `.env`, zmodyfikuj parametry do swoich nazw ceryfikatu, kluczy, hasła, nip i wykonaj komendę

```bash
 docker-compose -f compose_with_cert.yaml up -d
```

[Powrót do początku](../README.md)
