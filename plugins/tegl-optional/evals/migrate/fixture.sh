#!/usr/bin/env bash
set -eu
cat > App.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Optional" Version="4.0.0" />
    <PackageReference Include="Optional.Async" Version="1.3.0" />
  </ItemGroup>
</Project>
EOF
cat > OrderService.cs <<'EOF'
using Optional;
using Optional.Async;

public sealed record Order(int Id, decimal Total);

public sealed class OrderService(IOrderStore store)
{
    public async Task<Option<Order, string>> GetOrderAsync(int id)
    {
        var order = await store.FindAsync(id);
        return order == null ? Option.None<Order, string>("not found") : Option.Some<Order, string>(order);
    }

    public Task<Option<decimal, string>> GetTotalAsync(int id) =>
        GetOrderAsync(id).MapAsync(order => Task.FromResult(order.Total));
}

public interface IOrderStore
{
    Task<Order?> FindAsync(int id);
}
EOF
