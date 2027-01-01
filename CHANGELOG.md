# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!--
Please ADD ALL Changes to the UNRELEASED SECTION and not a specific release
-->

## [Unreleased]
### Security
- ruleset command no longer builds XPath queries from unvalidated values, preventing XPath injection
### Added
- Unit tests for Credfeto.DotNet.Code.Analysis.Overrides.Cmd
- Increased code coverage to 100% for Credfeto.DotNet.Code.Analysis.Overrides
- Benchmark regression test asserting linear allocation for IniFile parsing of large comment blocks
- Added a `--self-test` switch that proves the tool can start without doing any work (#74)
### Fixed
- Fixed InternalsVisibleTo declared via a csproj AssemblyAttribute item, violating a build check
- ruleset command now exits non-zero when a changes-file rule is missing from the target ruleset
- ruleset command rejects unsupported Action values in changes files instead of writing them verbatim
- IniFile round-trip no longer drops comments trailing the last property or section in a file
- globalconfig command now saves newly added rules instead of silently discarding them
- RuleSet.LoadAsync/SaveAsync use real async I/O and CancellationToken reaches the update commands
- IniFile parser accepts empty values, merges duplicate sections and keys, fixes inline comments (#42)
- Section.Save preserves property insertion order instead of Dictionary enumeration order
- Replaced backslash path separators with forward slashes in csproj and slnx files
- Program.Main catches Cocona host exceptions and logs a clean error with non-zero exit (fixes #64)
- Fixed RepositoryUrl and PackageProjectUrl package metadata so they point to the correct repository
### Changed
- Drop net9.0 target framework support; target net10.0 only (#51)
- IniFile parsing no longer copies comment lines in O(N^2) and Load(string) avoids a redundant copy
- Target .NET 11 and enable runtime-async (#70)
- Cmd tool is published as a Native AOT, trimmed dotnet tool (linux-x64 native package) (#71)
- Replaced Cocona with ConsoleAppFramework for command-line parsing (#71)
- Replaced Serilog with Microsoft.Extensions.Logging.Console; the log output format has changed (#71)
- Library Credfeto.DotNet.Code.Analysis.Overrides is marked IsAotCompatible
- SDK - Updated DotNet SDK to 11.0.101
- Target linux-x64 only so restore no longer downloads other platforms' runtime packs
- Updated Meziantou.Analyzer to 3.0.247 (2.0.212 no longer resolves, NU1603)
- Replaced ConsoleAppFramework with System.CommandLine so the trimmed, native AOT tool publishes
- Dependencies - Updated FunFair.Test to 6.4.8.3147 and xunit.v3.aot.mtp-v2 to 4.0.4
### Deprecated
### Removed
- Obsolete SecurityCodeScan.VS2019 and SourceLink.Create.CommandLine package references
### Deployment Changes

<!--
Releases that have at least been deployed to staging, BUT NOT necessarily released to live.  Changes should be moved from [Unreleased] into here as they are merged into the appropriate release branch
-->

## [1.0.4] - 2025-12-29
### Added
- Support for .globalconfig
### Changed
- SDK - Updated DotNet SDK to 10.0.101

## [1.0.3] - 2025-11-07
### Changed
- Dotnet 10

## [1.0.2] - 2025-09-11
### Changed
- SDK - Updated DotNet SDK to 9.0.305

## [1.0.1] - 2025-08-23
### Changed
- Used source generated logging
- Dependencies - Updated Credfeto.Version.Information.Generator to 1.0.114.790
- Dependencies - Updated FunFair.CodeAnalysis to 7.1.22.1366
- Dependencies - Updated Microsoft.Sbom.Targets to 4.1.1
- Dependencies - Updated Philips.CodeAnalysis.MaintainabilityAnalyzers to 1.8.0

## [1.0.0] - 2025-08-19
### Added
- Initial version
### Changed
- SDK - Updated DotNet SDK to 9.0.304

## [0.0.0] - Project created