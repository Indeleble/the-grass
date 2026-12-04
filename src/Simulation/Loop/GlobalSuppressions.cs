using System.Diagnostics.CodeAnalysis;

// The namespace is the one ADR-0002 declares. The rule protects consumers written in other .NET
// languages, and Simulation has none: mods only reference ModApi.
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Namespace fixed by ADR-0002; no consumers in other languages.",
    Scope = "namespace",
    Target = "~N:TheGrass.Simulation.Loop")]
