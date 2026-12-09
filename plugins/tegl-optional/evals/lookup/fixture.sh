#!/usr/bin/env bash
set -eu
cat > App.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Tegl.Optional" Version="5.0.0-preview.2" />
  </ItemGroup>
</Project>
EOF
cat > Error.cs <<'EOF'
public sealed record Error(string Code, string Description)
{
    public static Error NotFound(string code, string description) => new(code, description);
}
EOF
cat > UserService.cs <<'EOF'
public sealed record User(int Id, string Email, string Name);

public sealed class UserService(IReadOnlyList<User> users)
{
    public User? FindByEmail(string email) =>
        users.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
}
EOF
