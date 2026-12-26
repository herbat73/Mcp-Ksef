## Instalacja z kodu

[![Install in VS Code](https://img.shields.io/badge/VS_Code-Install-0098FF?style=flat-square&logo=visualstudiocode&logoColor=white)](https://vscode.dev/redirect?url=vscode%3Amcp%2Finstall%3F%7B%22name%22%3A%22markdown-to-html%22%2C%22gallery%22%3Afalse%2C%22command%22%3A%22docker%22%2C%22args%22%3A%5B%22run%22%2C%22-i%22%2C%22--rm%22%2C%22ghcr.io%2Fmicrosoft%2Fmcp-dotnet-samples%2Fmarkdown-to-html%3Alatest%22%5D%7D) [![Install in VS Code Insiders](https://img.shields.io/badge/VS_Code_Insiders-Install-24bfa5?style=flat-square&logo=visualstudiocode&logoColor=white)](https://insiders.vscode.dev/redirect?url=vscode-insiders%3Amcp%2Finstall%3F%7B%22name%22%3A%22markdown-to-html%22%2C%22gallery%22%3Afalse%2C%22command%22%3A%22docker%22%2C%22args%22%3A%5B%22run%22%2C%22-i%22%2C%22--rm%22%2C%22ghcr.io%2Fmicrosoft%2Fmcp-dotnet-samples%2Fmarkdown-to-html%3Alatest%22%5D%7D) [![Install in Visual Studio](https://img.shields.io/badge/Visual_Studio-Install-C16FDE?logo=visualstudio&logoColor=white)](https://aka.ms/vs/mcp-install?%7B%22name%22%3A%22markdown-to-html%22%2C%22gallery%22%3Afalse%2C%22command%22%3A%22docker%22%2C%22args%22%3A%5B%22run%22%2C%22-i%22%2C%22--rm%22%2C%22ghcr.io%2Fmicrosoft%2Fmcp-dotnet-samples%2Fmarkdown-to-html%3Alatest%22%5D%7D)

## Wymagania

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Visual Studio Code](https://code.visualstudio.com/) with
    - [C# Dev Kit](https://marketplace.visualstudio.com/items/?itemName=ms-dotnettools.csdevkit) extension

### Budowanie

Przy budowaniu programu potrzebujesz ściągnąć nuget z KSeF Clientem który dostępny jest tylko na GitHub Packages.

Aby uzyskać dostęp do pakietów z GitHub Packages, musisz utworzyć osobisty token dostępu (PAT) z odpowiednimi uprawnieniami.

Ścieżka:

```bash
GitHub -> Settings -> Developer settings -> Personal access tokens -> Tokens (classic) -> Generate new token -> Generate new token (classic)
```

W sekcji Wybierz zakresy zaznacz read:packages, a następnie wygeneruj i skopiuj wartość tokena (będzie widoczna tylko raz).

![GitHubPat token](../Images/GitHubPAT.jpg)

```bash
dotnet nuget add source "https://nuget.pkg.github.com/CIRFMF/index.json" --name github-cirf --username token --password TUTAJ_PAT_TOKEN --store-password-in-clear-text
```

### Uruchamianie serwera MCP

#### Na maszynie lokalnej

1. Uruchomienie serwera MCP.

 ```bash
 cd $REPOSITORY_ROOT/Mcp-Ksef.HybridApp
 dotnet run --project ./Mcp-Ksef.HybridApp
 ```

**Parametry**:

- `--http`: Przełącznik wskazujący, że serwer MCP ma działać jako serwer strumieniowy HTTP. Po dodaniu tego przełącznika adres URL serwera MCP będzie następujący: `http://localhost:5280`.
- `--use-ksef-production`: Przełącznik wskazujący czy należy użyć serwera produkcyjnego, domyślnie bez przełącznika MCP użyje serwera testowego.

**Zmienne środowiskowe**:

Ustaw zmienne środowiskowe potrzebne do dostępu do KSeF

- `KSEF_VATID`: - NIP firmy dla której chcesz użyć systemu KsEF
- `KSEF_CERTIFICATE_FILE`: - ścieżka do certyfikatu KSeF
- `KSEF_PRIVATE_KEY_FILE`: - ścieżka do klucz prywatnego wygenerowanego w systemie KSeF
- `KSEF_PRIVATE_KEY_PASSWORD`: - hasło do klucza prywatnego podanego do generacji klucza prywatnego w KSeF
lub
- `KSEF_TOKEN`: - token KSeF wygenerowany w systemie KsEF (dla wybranego systemu Test lub Produkcja).

Tryb `--http` używa dodatkowo:

- `MCP_API_KEY`: - klucz dostępu do serwera MCP (wymagany), zobacz [jak go wygenerować](RunAsDocker.md#klucz-dostępu-mcp_api_key)
- `AllowedHosts`: - nazwy hostów, pod którymi serwer przyjmuje żądania (domyślnie `localhost;127.0.0.1;[::1]`)

Przy uruchamianiu z kodu w środowisku Development klucz i ustawienia KSeF można zapisać w user secrets zamiast podawać je w poleceniu:

```bash
dotnet user-secrets set MCP_API_KEY "tutaj klucz dostępu" --project ./Mcp-Ksef.HybridApp
```

Z tymi parametrami możesz użyć serwera MCP w trybie HTTP strumieniowym z dostępem do systemu produkcyjnego (https://api.ksef.mf.gov.pl) jak:

```bash
dotnet run -e MCP_API_KEY='tutaj klucz dostępu' -e KSEF_TOKEN='tutaj wklej token ksef' -e KSEF_VATID='Tutaj NIP firmy' --project ./Mcp-Ksef.HybridApp -- --http --use-ksef-production 
```

Serwer uruchomi się domyślnie nasłuchując na porcie 5280

```bash
UWAGA: serwer HTTP udostępnia produkcyjne faktury KSeF każdemu, kto zna MCP_API_KEY. ...
Starting MCP KSeF for VatId : Tutaj NIP firmy
Serwer produkcyjny - KSeF API URL: https://api.ksef.mf.gov.pl
...
Now listening on: http://localhost:5280
```

Podobnie uruchomienie w trybie transportowym STDIO (bez --http) np. systemu testowego (nie wymaga parametru --use-ksef-production ani klucza MCP_API_KEY)

```bash
dotnet run -e KSEF_TOKEN='tutaj wklej token ksef' -e KSEF_VATID='Tutaj NIP firmy' --project ./Mcp-Ksef.HybridApp
```

Pozwoli na dostęp do KSeF API systemu testowego (https://api-test.ksef.mf.gov.pl)

Zatrzymanie serwera Ctrl-C

### Budowanie z dockerfile

Token GitHub jest przekazywany do budowania jako sekret BuildKit, więc nie zostaje w obrazie ani w jego historii. Ustaw go w zmiennej środowiskowej `NUGET_TOKEN`:

```bash
export NUGET_TOKEN=TUTAJ_PAT_TOKEN
docker build --secret id=nuget_token,env=NUGET_TOKEN . -t mcp-ksef
```

W PowerShell:

```powershell
$env:NUGET_TOKEN = "TUTAJ_PAT_TOKEN"
docker build --secret id=nuget_token,env=NUGET_TOKEN . -t mcp-ksef
```

Ta sama zmienna jest potrzebna dla pliku `compose_with_build.yaml`:

```bash
docker compose -f compose_with_build.yaml up --build
```

gdzie
TUTAJ_PAT_TOKEN = to twój GitHub token pobrany z GitHub jak we sekcji Budowanie

[Powrót do początku](../README.md)