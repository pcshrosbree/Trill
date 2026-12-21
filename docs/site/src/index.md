---
_layout: landing
---

# Trill (maintained fork)

Trill is a one-pass, in-memory streaming analytics engine for .NET, created at Microsoft Research, that runs temporal queries over live or recorded events.

This fork, maintained by Peter Shrosbree and not affiliated with Microsoft, fixes faults in the engine and keeps Trill working on current .NET: it targets .NET 10 and is tested on .NET 10 and .NET 11.

<ul class="trill-cards">
<li class="trill-card">
<a href="get-started.md">Get started</a>
<p>Build the library from source and run a first query, in C# or F#: the place to start.</p>
</li>
<li class="trill-card">
<a href="operators.md">Operators</a>
<p>The operator pages, grouped by category, each with a live diagram computed by Trill.</p>
</li>
<li class="trill-card">
<a href="xref:Microsoft.StreamProcessing">API reference</a>
<p>The library's public API, with its documentation comments.</p>
</li>
</ul>

## Try it

Drag an input event in the diagram below, and Trill, running in your browser, computes the output again. The [Where](operators/where.md) page explains this query.

<div class="trill-home-diagram"><div class="trill-marbles" data-op="where"></div></div>

## About this fork

- **Changes from Microsoft's Trill:** [CHANGELOG.md](https://github.com/pcshrosbree/Trill/blob/master/CHANGELOG.md) lists the breaking changes first, then the other changes.
- **Known faults:** some queries can still hang, or give wrong results with no error. The [open issues](https://github.com/pcshrosbree/Trill/issues) describe the ones found so far.
- **Microsoft's guides and samples:** Microsoft's original [guides](https://github.com/pcshrosbree/Trill/blob/master/docs/microsoft-guides-2018/README.md) and its [samples](https://github.com/microsoft/TrillSamples). The samples use Microsoft's 2019 package, not this fork.
- **Source:** the code is on [GitHub](https://github.com/pcshrosbree/Trill).
