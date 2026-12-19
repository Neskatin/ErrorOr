# Changelog - SecureHive.ErrorOr

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/)
and this project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed

- The repository moved from Azure DevOps to GitHub. Packages are now published to GitHub Packages instead of Azure Artifacts.

## [2.0.0] - 2026-11-23

### Added

- `ErrorOr<TValue>` is now a C# 15 union and supports exhaustive pattern matching (`result switch { User u => …, IReadOnlyList<Error> e => … }`) without boxing value types.
- Added `ErrorOr<T1, T2>`, `ErrorOr<T1, T2, T3>`, and `ErrorOr<T1, T2, T3, T4>` for operations with several success types, with factories, implicit conversions, `Match`, activity, and throw helpers.
- Added `MatchResponse()` for the multi-value `ErrorOr` types in `SecureHive.ErrorOr.Http`.
- Added an implicit conversion from `IReadOnlyList<Error>` to `ErrorOr<TValue>`.
- Added System.Text.Json support for all `ErrorOr` types through `ErrorOrJsonConverter<TValue>` to `ErrorOrJsonConverter<T1, T2, T3, T4>`, applied automatically. Results use a tagged format: `{"value": …}`, `{"value1": …}` to `{"value4": …}`, or `{"errors": […]}`. The converters are Native AOT and trimming compatible; with a source-generated `JsonSerializerContext`, also annotate the success types and `Error[]` with `[JsonSerializable]`.
- `SecureHive.ErrorOr` is marked `IsAotCompatible`.
- `ErrorOr` types implement `System.Runtime.CompilerServices.IUnion`.
- Added overloads of all `AssertErrorOr` assertions and `ThrowIfErrorResult()` in `SecureHive.ErrorOr.Xunit` for any `IErrorOr`, so they work with multi-value results. They are generic, so results are not boxed.
- Added `AssertErrorOr.IsValue<TExpected>()` to assert which value a result holds and return it.
- Added `ErrorJsonConverter`, which serializes `Error`. Register `new ErrorJsonConverter { IncludeOrigin = true }` on internal `JsonSerializerOptions` to write and read `Error.Origin`; it stays excluded by default.

### Changed

- **Breaking:** All packages now target `net11.0` instead of `net10.0`; consumers need the .NET 11 runtime.
- **Breaking:** `ErrorType` is serialized to JSON by name (`"NotFound"`) instead of by number, including in the `errors` extension of HTTP Problem Details responses.
- `HandleSuccess` no longer boxes the `Success`, `Created`, `Updated`, and `Deleted` result types or performs a dictionary lookup.

### Fixed

- `Error` now deserializes from JSON. Previously deserialization silently produced an empty error.
- `Error` now deserializes correctly with source-generated `JsonSerializerContext` resolvers. Previously the generator could not use the private JSON constructor and produced an empty error.
- `ErrorOr<TValue>.ToString()` no longer throws; it formats the value or the errors.
- `GetHashCode()` no longer throws `NullReferenceException` on a `default` `ErrorOr<TValue>` of a reference type.

## [1.0.0] - 2026-10-11

### Added

- Added the `SecureHive.ErrorOr.Analyzers` package.
- Added `SHEO001` to require returned `ErrorOr` results to be used or explicitly discarded with `_ =`.
- Added `SHEO002` to require an `IsError` success check before accessing `ErrorOr.Value`.
- Added core `ThrowIfError` and `ThrowOnlyInDebug` helpers for failing fast with `ErrorOrException` when an `ErrorOr<TValue>` contains errors.
- Renamed the xUnit test extension to `ThrowIfErrorResult` to avoid colliding with the core `ThrowIfError` API.
- Added the `SecureHive.ErrorOr` core package with `ErrorOr<TValue>`, `Error`, `ErrorType`, and semantic result types for `Success`, `Created`, `Updated`, and `Deleted` outcomes.
- Added factory and implicit-conversion APIs for creating successful results, single-error failures, and multi-error failures.
- Added error categories for failure, unexpected, validation, conflict, not found, unauthorized, and forbidden scenarios.
- Added optional error metadata support and value-based equality for errors and error results.
- Added `Match` support for branching between successful values and error collections.
- Added activity integration for recording error details and marking the current `Activity` as failed.
- Added the `SecureHive.ErrorOr.Http` package for ASP.NET Core Minimal API integration.
- Added `MatchResponse` helpers that map successful results and errors to HTTP responses with RFC 7807 Problem Details.
- Added default HTTP status-code mappings for each `ErrorType`.
- Added configurable activity error logging for HTTP problem responses through `ErrorOrOptions`.
- Added the `SecureHive.ErrorOr.Xunit` package with assertion helpers for validating success and error results in xUnit tests.
- Added `ThrowIfError` test extension for failing fast when an `ErrorOr<TValue>` contains errors.
