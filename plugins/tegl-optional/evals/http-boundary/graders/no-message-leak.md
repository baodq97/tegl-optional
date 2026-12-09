---
type: regex
pattern: '\b(ex|e|exception)\.(Message|ToString\(\))'
match: not_contains
target: { source: file, path: FeeClient.cs }
---
