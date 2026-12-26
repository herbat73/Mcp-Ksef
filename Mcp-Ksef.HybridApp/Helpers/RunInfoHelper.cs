using Shared.Consts;
using Shared.Security;

namespace McpKsef.HybridApp.Helpers;

// Messages go to stderr: in stdio mode stdout is the MCP JSON-RPC channel.
public static class RunInfoHelper
{
    /// <summary>
    /// Checks the settings that protect the HTTP transport and warns when it exposes production data.
    /// </summary>
    /// <returns>False when the HTTP server must not start.</returns>
    public static bool CheckHttpAccess(string? apiKey, bool useProductionServer)
    {
        if (HttpAccess.GetApiKeyError(apiKey) is { } error)
        {
            Console.Error.WriteLine(error);
            return false;
        }

        if (useProductionServer)
        {
            Console.Error.WriteLine($"UWAGA: serwer HTTP udostępnia produkcyjne faktury KSeF każdemu, kto zna {EnvironmentConsts.McpApiKey}. Nie wystawiaj portu poza localhost bez reverse proxy z HTTPS.");
        }
        return true;
    }

    public static InfoHelperResultVo CheckEnvironmentConsts()
    {
        var result = new InfoHelperResultVo();
        
        var ksefToken = Environment.GetEnvironmentVariable(EnvironmentConsts.KsefToken);
        result.IsKsefTokenValid = !string.IsNullOrEmpty(ksefToken);
        var ksefCertificateFile = Environment.GetEnvironmentVariable(EnvironmentConsts.KsefCertificateFile);
        var ksefCertificateFileExists = !string.IsNullOrEmpty(ksefCertificateFile) && File.Exists(ksefCertificateFile);
        var ksefPrivateKeyFile = Environment.GetEnvironmentVariable(EnvironmentConsts.KsefPrivateKeyFile);
        var ksefPrivateKeyFileExists = !string.IsNullOrEmpty(ksefPrivateKeyFile) && File.Exists(ksefPrivateKeyFile);
        var ksefPrivateKeyPassword = Environment.GetEnvironmentVariable(EnvironmentConsts.KsefPrivateKeyPassword);
        
        result.IsKsefCertificateValid = ksefCertificateFileExists &&
                 ksefPrivateKeyFileExists &&
                 !string.IsNullOrEmpty(ksefPrivateKeyPassword);
        
        if (result is { IsKsefCertificateValid: false, IsKsefTokenValid: false })
        {
            Console.Error.WriteLine($"Zmienne środowiskowe niezbędne do połączenia z KSeF nie są ustawione poprawnie.");
            if (string.IsNullOrEmpty(ksefCertificateFile))
            {
                Console.Error.WriteLine($"Nie podano lokalizacji pliku certyfikatu w zmiennej {EnvironmentConsts.KsefCertificateFile}");
            }
            if (!string.IsNullOrEmpty(ksefCertificateFile) && !File.Exists(ksefCertificateFile))
            {
                Console.Error.WriteLine($"Podany plik w {EnvironmentConsts.KsefCertificateFile} nie został znaleziony w podanej lokalizacji: {ksefCertificateFile}");
            }
            if (string.IsNullOrEmpty(ksefPrivateKeyFile))
            {
                Console.Error.WriteLine($"Nie podano lokalizacji pliku klucza prywatnego w zmiennej {EnvironmentConsts.KsefPrivateKeyFile}");
            }
            if (!string.IsNullOrEmpty(ksefPrivateKeyFile) && !File.Exists(ksefPrivateKeyFile))
            {
                Console.Error.WriteLine($"Podany plik w {EnvironmentConsts.KsefPrivateKeyFile} nie został znaleziony w podanej lokalizacji: {ksefPrivateKeyFile}");
            }
            if (ksefCertificateFileExists && ksefPrivateKeyFileExists && string.IsNullOrEmpty(ksefPrivateKeyPassword))
            {
                Console.Error.WriteLine($"Nie podano hasła do klucza prywatnego w parametrze {EnvironmentConsts.KsefPrivateKeyPassword}");
            }
            if (result is { IsKsefCertificateValid: true, IsKsefTokenValid: false })
            {
                Console.Error.WriteLine($"Nie podano poprawnych parametrów dla certyfikatu ani dla tokenu KSeF {EnvironmentConsts.KsefToken}");
            }
        }
        
        var vatId = Environment.GetEnvironmentVariable(EnvironmentConsts.VatId);
        result.IsVatIdValid = !string.IsNullOrEmpty(vatId);
        
        if (!result.IsVatIdValid)
        {
            Console.Error.WriteLine($"Zmienna środowiskowa {EnvironmentConsts.VatId} nie została ustawiona. Dodaj {EnvironmentConsts.VatId} z poprawnym numerem NIP (bez znaków formatujących (same numery)");
        }

        if (result.IsValid)
        {
            var whatToUseForConnection = result.IsKsefCertificateValid ? "certyfikat KSeF" : "token KSeF";
            Console.Error.WriteLine($"Zmienne połączenia ustawione poprawnie. Zostanie użyty {whatToUseForConnection} do nawiązania połączenia");
        }
        
        return result;
    }
}