# Rydra.Trill

Trill is a high-performance, one-pass, in-memory streaming analytics engine. It runs temporal queries over streams of events, and compiles columnar code at run time for speed.

This package is an independent fork of [microsoft/Trill](https://github.com/microsoft/Trill), maintained by Peter Shrosbree, for current .NET: it targets .NET 10 and is tested on .NET 10 and .NET 11. It is not affiliated with Microsoft. Microsoft last released Trill in 2021; this fork fixes how it runs on modern .NET, and other faults.

- **Install:** `dotnet add package Rydra.Trill --prerelease` while only previews are published; then `dotnet add package Rydra.Trill`.
- **Namespace:** the assembly and namespace remain `Microsoft.StreamProcessing`, so existing code keeps its `using` directives. The fork changes some behaviour; <https://github.com/pcshrosbree/Trill> lists the changes.
- **Do not reference both** this package and Microsoft's `Trill` package: they contain the same assembly.
- **Documentation:** the operator reference, with live diagrams computed by Trill, is at <https://pcshrosbree.github.io/Trill/>.
- **Source and issues:** <https://github.com/pcshrosbree/Trill>

Trill is licensed under the MIT License. Copyright (c) Microsoft Corporation. Copyright (c) 2026 Peter Shrosbree.
