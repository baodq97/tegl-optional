---
max_turns: 20
allowed_tools: [Read, Glob, Grep, Skill, Edit, Write]
---

This project uses the Tegl.Optional package (see App.csproj). Change `FindByEmail` in UserService.cs so it returns an `Option<User, Error>` instead of a nullable user: when no user matches, the result should carry `Error.NotFound("User.NotFound", ...)`. Edit the file directly.
