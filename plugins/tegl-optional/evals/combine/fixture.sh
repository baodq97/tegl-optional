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
cat > MasterDataService.cs <<'EOF'
using Tegl.Optional;

public sealed record Error(string Code, string Description);
public sealed record MasterData(string[] Categories, string[] Types, string[] Severities, string[] Notes);

public sealed class MasterDataService(IMasterDataSource source)
{
    public async Task<Option<MasterData, Error>> BuildMasterDataAsync(CancellationToken ct)
    {
        var categoriesTask = source.GetCategoriesAsync(ct);
        var typesTask = source.GetTypesAsync(ct);
        var severitiesTask = source.GetSeveritiesAsync(ct);
        var notesTask = source.GetNotesAsync(ct);
        await Task.WhenAll(categoriesTask, typesTask, severitiesTask, notesTask);

        var categories = categoriesTask.Result;
        var types = typesTask.Result;
        var severities = severitiesTask.Result;
        var notes = notesTask.Result;

        if (!categories.HasValue)
            return Option.None<MasterData, Error>(categories.Match(_ => new Error("Unexpected", "Should not reach here"), e => e));
        if (!types.HasValue)
            return Option.None<MasterData, Error>(types.Match(_ => new Error("Unexpected", "Should not reach here"), e => e));
        if (!severities.HasValue)
            return Option.None<MasterData, Error>(severities.Match(_ => new Error("Unexpected", "Should not reach here"), e => e));
        if (!notes.HasValue)
            return Option.None<MasterData, Error>(notes.Match(_ => new Error("Unexpected", "Should not reach here"), e => e));

        return Option.Some<MasterData, Error>(new MasterData(
            categories.Match(v => v, _ => []),
            types.Match(v => v, _ => []),
            severities.Match(v => v, _ => []),
            notes.Match(v => v, _ => [])));
    }
}

public interface IMasterDataSource
{
    Task<Option<string[], Error>> GetCategoriesAsync(CancellationToken ct);
    Task<Option<string[], Error>> GetTypesAsync(CancellationToken ct);
    Task<Option<string[], Error>> GetSeveritiesAsync(CancellationToken ct);
    Task<Option<string[], Error>> GetNotesAsync(CancellationToken ct);
}
EOF
