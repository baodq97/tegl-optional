---
type: regex
pattern: 'using Optional(\.Async)?;'
match: not_contains
target: { source: file, path: OrderService.cs }
---
