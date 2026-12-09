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
    public static Error Failure(string code, string description) => new(code, description);
}
EOF
cat > FeeClient.cs <<'EOF'
using System.Net.Http.Json;
using Tegl.Optional;

public sealed record Fee(string Name, decimal Amount);

public sealed class FeeClient(HttpClient http)
{
    public async Task<Option<Fee[], Error>> GetFeesAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var fees = await http.GetFromJsonAsync<Fee[]>(url, cancellationToken);
            return Option.Some<Fee[], Error>(fees ?? []);
        }
        catch (Exception ex)
        {
            return Option.None<Fee[], Error>(Error.Failure("Fees.Failed", ex.Message));
        }
    }
}
EOF
