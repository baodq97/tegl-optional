using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
    Scope = "namespaceanddescendants", Target = "~N:Tegl.Optional",
    Justification = "Option/Optional are Visual Basic keywords, but they are the name of this library and its core type; renaming would make it a different library. VB callers can escape them with brackets.")]
