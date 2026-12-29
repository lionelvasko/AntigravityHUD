# Security Policy

## Supported Versions

| Version | Security Updates |
| --- | --- |
| `1.2.x` | Supported |
| `1.1.x` | Security fixes only |
| `< 1.1.0` | Unsupported |

## Privacy & Architecture

- **Local-first:** all settings, caches, and quota history stay inside the user's `%LOCALAPPDATA%\AntigravityHUD\` directory.
- **Zero telemetry:** the app never sends usage statistics, crash reports, or credentials to third parties.
- **Verified updates:** `AppUpdateService` verifies the `AntigravityHUD-Setup.exe.sha256` checksum after download (when published) and immediately deletes tampered files.
- **Zip-slip protection:** the installer validates every archive extraction path against the target installation directory.

## Reporting a Vulnerability

Please **do not open a public issue** for security vulnerabilities. Report them privately via GitHub **Security Advisories**, and we will respond promptly.
