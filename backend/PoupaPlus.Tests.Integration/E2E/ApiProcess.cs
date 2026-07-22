using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using PoupaPlus.Tests.Integration.Infrastructure;

namespace PoupaPlus.Tests.Integration.E2E;

internal sealed class ApiProcess : IAsyncDisposable
{
    private readonly Process _process;
    private readonly string _keysPath;
    private readonly string _certificateThumbprint;
    private readonly StringBuilder _output = new();
    private readonly object _outputLock = new();

    private ApiProcess(
        Process process,
        Uri baseAddress,
        string keysPath,
        string certificateThumbprint)
    {
        _process = process;
        BaseAddress = baseAddress;
        _keysPath = keysPath;
        _certificateThumbprint = certificateThumbprint;
    }

    public Uri BaseAddress { get; }


    public static async Task<ApiProcess> StartAsync(
        PostgresFixture database,
        int loginPermitLimit = 1_000)
    {
        var port = ReservePort();
        var baseAddress = new Uri("https://127.0.0.1:" + port);
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var targetFramework = new DirectoryInfo(AppContext.BaseDirectory).Name;
        var backendRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../"));
        var apiProjectPath = Path.Combine(backendRoot, "PoupaPlus.Api");
        var apiDllPath = Path.Combine(
            apiProjectPath,
            "bin",
            configuration,
            targetFramework,
            "PoupaPlus.Api.dll");

        if (!File.Exists(apiDllPath))
        {
            throw new FileNotFoundException(
                "The API executable was not built for the integration-test configuration.",
                apiDllPath);
        }

        var keysPath = Path.Combine(Path.GetTempPath(), "PoupaPlus.E2E", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(keysPath);
        var certificate = CreateCertificate(keysPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = apiProjectPath,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add(apiDllPath);
        startInfo.ArgumentList.Add("--urls");
        startInfo.ArgumentList.Add(baseAddress.ToString());
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
        startInfo.Environment["ConnectionStrings__Postgres"] = database.ConnectionString;
        startInfo.Environment["DataProtection__KeysPath"] = keysPath;
        startInfo.Environment["EnableHttpsRedirection"] = "false";
        startInfo.Environment["ASPNETCORE_Kestrel__Certificates__Default__Path"] =
            certificate.Path;
        startInfo.Environment["ASPNETCORE_Kestrel__Certificates__Default__Password"] =
            certificate.Password;
        startInfo.Environment["Logging__LogLevel__Default"] = "Warning";
        startInfo.Environment["Security__RateLimits__login__PermitLimit"] =
            loginPermitLimit.ToString(CultureInfo.InvariantCulture);
        startInfo.Environment["Security__RateLimits__login__WindowSeconds"] = "60";
        startInfo.Environment["Security__RateLimits__registration__PermitLimit"] = "1000";
        startInfo.Environment["Security__RateLimits__recovery__PermitLimit"] = "1000";
        startInfo.Environment["Security__RateLimits__synchronization__PermitLimit"] = "1000";

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };
        var host = new ApiProcess(process, baseAddress, keysPath, certificate.Thumbprint);
        process.OutputDataReceived += (_, eventArgs) => host.Capture(eventArgs.Data);
        process.ErrorDataReceived += (_, eventArgs) => host.Capture(eventArgs.Data);

        if (!process.Start())
        {
            await host.DisposeAsync();
            throw new InvalidOperationException("The API process could not be started.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await host.WaitUntilReadyAsync();
            return host;
        }
        catch
        {
            await host.DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateClient()
    {
        var expectedThumbprint = _certificateThumbprint;
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        };
        handler.SslOptions.RemoteCertificateValidationCallback = (_, certificate, _, _) =>
            certificate is not null &&
            string.Equals(
                certificate.GetCertHashString(HashAlgorithmName.SHA256),
                expectedThumbprint,
                StringComparison.OrdinalIgnoreCase);

        return new HttpClient(handler)
        {
            BaseAddress = BaseAddress,
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process.Dispose();
        try
        {
            Directory.Delete(_keysPath, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private async Task WaitUntilReadyAsync()
    {
        using var client = CreateClient();
        for (var attempt = 0; attempt < 150; attempt++)
        {
            if (_process.HasExited)
            {
                throw new InvalidOperationException(
                    "The API process exited before becoming ready." +
                    Environment.NewLine +
                    GetOutput());
            }

            try
            {
                using var response = await client.GetAsync("/api/v1/health");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(100);
        }

        throw new TimeoutException(
            "The API process did not become ready within 15 seconds." +
            Environment.NewLine +
            GetOutput());
    }

    private void Capture(string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (_outputLock)
        {
            _output.AppendLine(line);
        }
    }

    private string GetOutput()
    {
        lock (_outputLock)
        {
            return _output.ToString();
        }
    }

    private static (string Path, string Password, string Thumbprint) CreateCertificate(
        string directory)
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=localhost",
            key,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var subjectAlternativeNames = new SubjectAlternativeNameBuilder();
        subjectAlternativeNames.AddDnsName("localhost");
        subjectAlternativeNames.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(subjectAlternativeNames.Build());
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddDays(1));
        var path = Path.Combine(directory, "e2e-server.pfx");
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, password));
        return (
            path,
            password,
            certificate.GetCertHashString(HashAlgorithmName.SHA256));
    }

    private static int ReservePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
