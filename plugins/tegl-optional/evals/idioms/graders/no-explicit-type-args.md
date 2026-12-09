---
type: regex
pattern: 'Option\.(Some|None)<[^>]+>\('
match: not_contains
target: { source: file, path: PaymentService.cs }
---
