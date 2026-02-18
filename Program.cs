using System.Net;
using System.Text.Json;
using System.CommandLine;
using System.CommandLine.Parsing;
using Titanium.Web.Proxy;
using Titanium.Web.Proxy.EventArguments;
using Titanium.Web.Proxy.Models;

class Program
{
    static string? _fqdnFilter;

    static Task<int> Main(string[] args)
    {
        var fqdnOption = new Option<string?>("--fqdn", "-f");
        var rootCommand = new RootCommand("Run local proxy and log HTTP request/response traffic.");
        rootCommand?.Options.Add(fqdnOption);

        ParseResult parseResult = rootCommand?.Parse(args);
        if (parseResult != null && parseResult.Errors.Count == 0)
        {
            string fqdn = parseResult.GetValue(fqdnOption) ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(fqdn))
            {
                Console.WriteLine($"Starting proxy with FQDN filter: {fqdn}");
                RunProxyAsync(fqdn).GetAwaiter().GetResult();
            }
            else
            {
                Console.WriteLine("Starting proxy without FQDN filter.");
                RunProxyAsync(null).GetAwaiter().GetResult();
            }
        }
        else
        {
            foreach (ParseError parseError in parseResult?.Errors)
            {
                Console.Error.WriteLine(parseError.Message);
            }
        }

        return Task.FromResult(0);
    }

    static async Task RunProxyAsync(string? fqdn)
    {
        _fqdnFilter = NormalizeHost(fqdn);

        var proxyServer = new ProxyServer();

        // If you want HTTP/2 support (where supported by the lib/version):
        // proxyServer.EnableHttp2 = true;

        // Create & trust the root CA cert used for HTTPS MITM
        // (TrustRootCertificate installs it into the OS trust store)
        proxyServer.CertificateManager.EnsureRootCertificate();
        proxyServer.CertificateManager.TrustRootCertificate(true); // user store
        // For machine store you typically need admin and may use different overloads in some versions.

        proxyServer.BeforeRequest += OnRequest;
        proxyServer.BeforeResponse += OnResponse;

        var endPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, 8888, true);
        proxyServer.AddEndPoint(endPoint);

        proxyServer.Start();

        // Set as system proxy so most apps route through it
        proxyServer.SetAsSystemProxy(endPoint, ProxyProtocolType.AllHttp);

        if (!string.IsNullOrWhiteSpace(_fqdnFilter))
        {
            Console.WriteLine($"Proxy running on 127.0.0.1:8888 (filter: {_fqdnFilter}). Press ENTER to stop...");
        }
        else
        {
            Console.WriteLine("Proxy running on 127.0.0.1:8888. Press ENTER to stop...");
        }
        Console.ReadLine();

        proxyServer.DisableAllSystemProxies();
        proxyServer.Stop();
    }

    static async Task OnRequest(object sender, SessionEventArgs e)
    {
        var req = e.HttpClient.Request;

        if (!ShouldLog(req.Url))
        {
            return;
        }

        string? body = null;
        if (req.HasBody)
        {
            // Read body during request phase
            body = await e.GetRequestBodyAsString();
        }

        var record = new
        {
            type = "request",
            url = req.Url,
            method = req.Method,
            headers = req.Headers?.Select(h => new { h.Name, h.Value }),
            body
        };

        Console.WriteLine(JsonSerializer.Serialize(record));
        
    }

    static async Task OnResponse(object sender, SessionEventArgs e)
    {
        var req = e.HttpClient.Request;
        var resp = e.HttpClient.Response;

        if (!ShouldLog(req.Url))
        {
            return;
        }

        string? body = null;
        if (resp.HasBody)
        {
            // MUST read in BeforeResponse to reliably access body
            body = await e.GetResponseBodyAsString();
        }

        var record = new
        {
            type = "response",
            url = req.Url,
            statusCode = resp.StatusCode,
            headers = resp.Headers?.Select(h => new { h.Name, h.Value }),
            body
        };

        Console.WriteLine(JsonSerializer.Serialize(record));
    }

    static string? NormalizeHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        return host.Trim().Trim('.').ToLowerInvariant();
    }

    static bool ShouldLog(string? url)
    {
        if (string.IsNullOrWhiteSpace(_fqdnFilter))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var host = uri.Host.Trim().Trim('.').ToLowerInvariant();
        return string.Equals(host, _fqdnFilter, StringComparison.Ordinal);
    }
}