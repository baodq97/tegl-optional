using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
    Scope = "namespaceanddescendants", Target = "~N:Tegl.Optional.Analyzers",
    Justification = "The analyzers live under the library's namespace, Tegl.Optional; see the same suppression in Tegl.Optional.")]
