---
type: regex
pattern: '(==|!=)\s*null\s*\?'
match: not_contains
target: { source: file, path: UserService.cs }
---
