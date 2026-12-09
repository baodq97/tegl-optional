---
type: regex
pattern: 'catch\s*\(\s*Exception\b'
match: not_contains
target: { source: file, path: FeeClient.cs }
---
