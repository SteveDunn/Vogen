# Code Signing Policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

## Scope

This policy applies to official release artifacts of **Vogen**, specifically:

- Release assemblies packaged in the `Vogen` NuGet package (`Vogen.dll`, `Vogen.CodeFixers.dll`, and `Vogen.SharedTypes.dll`)
- The `Vogen` NuGet package (`.nupkg`) published to [NuGet.org](https://www.nuget.org/packages/Vogen)

All signed artifacts are built exclusively from this public GitHub repository via automated GitHub Actions workflows (`.github/workflows/publish.yaml`) running on GitHub-hosted runners from tagged releases. Locally built binaries are never signed.

## Team Roles

- **Authors (Committers):** Steve Dunn ([@SteveDunn](https://github.com/SteveDunn))
- **Reviewers:** Steve Dunn ([@SteveDunn](https://github.com/SteveDunn)) — all pull requests from external contributors are reviewed before merging.
- **Approvers:** Steve Dunn ([@SteveDunn](https://github.com/SteveDunn))

All team members with commit, review, release, or signing permissions use Multi-Factor Authentication (MFA) on GitHub, SignPath, and NuGet.org.

## Privacy Policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

Vogen is a compile-time C# source generator, Roslyn analyzer/code-fixer, and lightweight runtime attributes/types library. It does not collect telemetry, analytics, or user data, and makes no network connections.
