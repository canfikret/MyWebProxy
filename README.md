# MyWebProxy

A lightweight local HTTP/HTTPS proxy logger built with [Titanium.Web.Proxy](https://github.com/justcoding121/titanium-web-proxy).

## Features

- Intercepts request and response traffic on `127.0.0.1:8888`
- Logs traffic as JSON to console
- Optional host filtering with `--fqdn` (or `-f`)

## Requirements

- .NET SDK 10.0+
- Windows (recommended for system proxy + certificate trust behavior)

## Run

```bash
dotnet restore
dotnet run
```

Run with FQDN filter:

```bash
dotnet run -- --fqdn api.example.com
# or
dotnet run -- -f api.example.com
```

## Configure proxy in `cmd.exe`

### `curl` (environment variables)

Set proxy variables (use full URL with `http://`):

```cmd
set HTTP_PROXY=http://127.0.0.1:8888
set HTTPS_PROXY=http://127.0.0.1:8888
set http_proxy=http://127.0.0.1:8888
set https_proxy=http://127.0.0.1:8888
set ALL_PROXY=http://127.0.0.1:8888
set NO_PROXY=169.254.169.254,localhost,127.0.0.1
```

Verify values and test:

```cmd
set http
set https
curl -v --proxy http://127.0.0.1:8888 https://bing.com
```

Clear variables in current `cmd` session:

```cmd
set HTTP_PROXY=
set HTTPS_PROXY=
set http_proxy=
set https_proxy=
set ALL_PROXY=
set NO_PROXY=
```

### WinHTTP (`netsh`)

WinHTTP does not use `HTTP_PROXY` / `HTTPS_PROXY`; configure it with `netsh` (run elevated `cmd`):

```cmd
netsh winhttp show proxy
netsh winhttp set proxy proxy-server="http=127.0.0.1:8888;https=127.0.0.1:8888" bypass-list="localhost;127.0.0.1;169.254.169.254"
netsh winhttp show proxy
```

Reset WinHTTP proxy:

```cmd
netsh winhttp reset proxy
```

## Notes

- On first run, a local root certificate is created and trusted for HTTPS inspection.
- This project is for local debugging/testing. Use only on systems and traffic you are authorized to inspect.

## Publish to GitHub

```bash
git init
git add .
git commit -m "Initial commit"
git branch -M main
git remote add origin https://github.com/<your-user>/<your-repo>.git
git push -u origin main
```
