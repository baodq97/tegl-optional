---
type: regex
pattern: 'Optional\.Async'
match: not_contains
target: { source: file, path: App.csproj }
---
