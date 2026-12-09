---
max_turns: 20
allowed_tools: [Read, Glob, Grep, Skill, Edit, Write]
---

`BuildMasterDataAsync` in MasterDataService.cs is long and full of sentinels. Simplify it, keeping the behavior: the four calls run in parallel and the first error (in that order) wins. Edit the file directly.
