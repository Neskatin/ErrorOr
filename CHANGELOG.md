# Changelog - SecureHive.ErrorOr

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/)
and this project adheres to [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-21

### Added

- `SecureHive.ErrorOr` core package targeting `net11.0`, Native AOT and trimming compatible.
  - `ErrorOr<TValue>` as a C# 15 union (`IUnion`) with exhaustive pattern matching and no boxing of value types.
  - `ErrorOr<T1, T2>` to `ErrorOr<T1, T2, T3, T4>` for operations with several success types.
  - `Error` with `ErrorType` categories (failure, unexpected, validation, conflict, not found, unauthorized, forbidden), optional metadata, and value-based equality.
  - Semantic result types `Success`, `Created`, `Updated`, and `Deleted`.
  - Factories and implicit conversions from values, a single `Error`, and `IReadOnlyList<Error>`.
  - `Match`, `ThrowIfError`, `ThrowOnlyInDebug`, and `Activity` integration for recording errors.
  - System.Text.Json support through `ErrorOrJsonConverter` (tagged format: `{"value": …}`, `{"value1": …}` to `{"value4": …}`, or `{"errors": […]}`) and `ErrorJsonConverter`, with `ErrorType` serialized by name and `Error.Origin` excluded unless `IncludeOrigin` is set. With a source-generated `JsonSerializerContext`, annotate the success types and `Error[]` with `[JsonSerializable]`.
- `SecureHive.ErrorOr.Http` package for ASP.NET Core Minimal APIs with `MatchResponse` helpers mapping results to HTTP responses and RFC 7807 Problem Details, default status-code mappings per `ErrorType`, and configurable activity error logging through `ErrorOrOptions`.
- `SecureHive.ErrorOr.Xunit` package with `AssertErrorOr` assertions (including `IsValue<TExpected>()`) and `ThrowIfErrorResult()` for any `IErrorOr` without boxing.
- `SecureHive.ErrorOr.Analyzers` package:
  - `SHEO001` requires returned `ErrorOr` results to be used or explicitly discarded with `_ =`.
  - `SHEO002` requires an `IsError` check before accessing `ErrorOr.Value`.
- Packages are published to GitHub Packages.
