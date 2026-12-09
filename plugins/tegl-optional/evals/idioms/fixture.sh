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
cat > PaymentService.cs <<'EOF'
using Tegl.Optional;
using Tegl.Optional.Unsafe;

public sealed record Error(string Code, string Description)
{
    public static Error NotFound(string code, string description) => new(code, description);
    public static Error Validation(string code, string description) => new(code, description);
}
public sealed record Payment(int Id, decimal Amount, string Currency);

public sealed class PaymentService(IPaymentStore store)
{
    public Option<Payment, Error> GetPayment(int id)
    {
        var payment = store.Find(id);
        return payment != null
            ? Option.Some<Payment, Error>(payment)
            : Option.None<Payment, Error>(Error.NotFound("Payment.NotFound", $"Payment {id} not found"));
    }

    public Option<Payment, Error> GetValidPayment(int id) =>
        GetPayment(id).Filter(p => p.Amount > 0, Error.Validation("Payment.Amount", "Amount must be positive"));

    public IReadOnlyList<Payment> GetExisting(IEnumerable<int> ids) =>
        ids.Select(GetPayment)
           .Where(p => p.HasValue)
           .Select(p => p.ValueOrFailure())
           .ToList();
}

public interface IPaymentStore
{
    Payment? Find(int id);
}
EOF
