---
title: "Layers Inside a Module"
description: "How each RiverBooks module's folders map to Domain, Application, Infrastructure and Presentation layers"
summary: "Which folder is which layer, the one dependency rule, and how NsDepCop enforces it"
date: 2026-12-09
weight: 5
---

In a modular monolith, a module's domain code, use cases, endpoints and infrastructure usually live in **one project**. Nothing stops an endpoint from calling Redis or `DbContext` directly: the package is already referenced, so it compiles. This page explains the layers RiverBooks uses inside a module and how it turns "don't do that" into a compile error.

## The Four Layers

| Layer | Job | Depends on |
|---|---|---|
| **Domain** | Entities, value objects, domain events, business rules | Nothing else in the module |
| **Application** | Use cases (commands, queries, handlers), integration event handlers | Domain, and interfaces it declares for what it needs |
| **Infrastructure** | EF Core, Redis, MongoDB, email: implementations of those interfaces | Domain and Application |
| **Presentation** | HTTP endpoints | Application (usually through Mediator) |

## Which Folder Is Which Layer

The modules don't all use the same folder names, so here's the mapping:

| Layer | Users | OrderProcessing | Books (flat) |
|---|---|---|---|
| Presentation | `CartEndpoints`, `UserEndpoints` | `Endpoints` | `BookEndpoints` |
| Application | `UseCases`, `Integrations` | `UseCases`, `Integrations` | `BookService`, `Integrations` |
| Domain | `Domain`, `Interfaces` | `Domain`, `Interfaces` | `Book`, repository interfaces |
| Infrastructure | `Data` | `Infrastructure` | `Data` |

`Interfaces` holds the abstractions the inner layers need, such as `IOrderRepository` and `IOrderAddressCache`. They're declared in terms of domain types, and Infrastructure implements them. It sits at the edge of the Domain layer: `Interfaces` may use Domain types, but Domain doesn't use `Interfaces` (OrderProcessing enforces that with its own rule).

## The Rule

**Source code dependencies point inward: Presentation and Infrastructure depend on Application and Domain, never the other way around, and Presentation never uses Infrastructure directly.** The one exception is the module's service registration class (for example `OrderProcessingModuleServicesExtensions`). It's the module's composition root, so it has to know about every layer in order to wire interfaces to implementations.

"Infrastructure" means both the module's own infrastructure namespace (`RiverBooks.OrderProcessing.Infrastructure`, `RiverBooks.Users.Data`) **and** the infrastructure libraries themselves (`Microsoft.EntityFrameworkCore`, `StackExchange.Redis`). Banning only the first still lets an endpoint inject `IConnectionMultiplexer` and talk to Redis.

## How It's Enforced

Each layered module's `config.nsdepcop` encodes the rule, so breaking it fails the build. See [Dependency Rules (NsDepCop)]({{< relref "nsdepcop" >}}) for how NsDepCop works and the full list of rules. The infrastructure library rules look like this:

```xml
<!-- RiverBooks.OrderProcessing/config.nsdepcop -->
<Disallowed From="RiverBooks.OrderProcessing.Endpoints.*" To="StackExchange.Redis.*" />
<Disallowed From="RiverBooks.OrderProcessing.Endpoints.*" To="Microsoft.EntityFrameworkCore.*" />
<Disallowed From="RiverBooks.OrderProcessing.UseCases.*"  To="StackExchange.Redis.*" />
<Disallowed From="RiverBooks.OrderProcessing.UseCases.*"  To="Microsoft.EntityFrameworkCore.*" />
<Disallowed From="RiverBooks.OrderProcessing.Integrations.*" To="StackExchange.Redis.*" />
<Disallowed From="RiverBooks.OrderProcessing.Integrations.*" To="Microsoft.EntityFrameworkCore.*" />
<Disallowed From="RiverBooks.OrderProcessing.Domain.*"    To="Microsoft.EntityFrameworkCore.*" />
```

Users has the same EF Core rules for its `Domain`, `UseCases`, `Integrations`, `CartEndpoints` and `UserEndpoints` folders, and keeps both endpoint folders out of `Data`.

## Worked Example: `FlushCache`

OrderProcessing has a development-only endpoint that clears its Redis address cache. It used to look like this:

```csharp
using StackExchange.Redis;

namespace RiverBooks.OrderProcessing.Endpoints;

internal class FlushCache : EndpointWithoutRequest
{
  private readonly IDatabase _db;

  public FlushCache(IConnectionMultiplexer connectionMultiplexer)
  {
    _db = connectionMultiplexer.GetDatabase();
  }

  public override async Task HandleAsync(CancellationToken ct = default)
  {
    await _db.ExecuteAsync("FLUSHDB");
  }
}
```

The endpoint, part of Presentation, talks straight to Redis. With the rules above in place, the build fails:

```text
error NSDEPCOP01: Illegal namespace reference:
  RiverBooks.OrderProcessing.Endpoints->StackExchange.Redis (Type: FlushCache->IDatabase)
```

The fix is the same one you'd use for any other infrastructure concern: put the operation behind the interface the module already has for that cache, implement it in Infrastructure, and depend on the interface.

```csharp
// Interfaces/IOrderAddressCache.cs
internal interface IOrderAddressCache
{
  Task<Result<OrderAddress>> GetByIdAsync(Guid id);
  Task<Result> StoreAsync(OrderAddress orderAddress);
  Task FlushAsync(); // new
}

// Infrastructure/RedisOrderAddressCache.cs
public async Task FlushAsync()
{
  // SCAN for keys starting with "OrderProcessing:OrderAddress:" and DEL them in batches
}

// Endpoints/FlushCache.cs
public FlushCache(IOrderAddressCache addressCache, IHostEnvironment environment)
```

The endpoint no longer knows the cache is Redis. As a bonus, it can now be unit tested with a substitute `IOrderAddressCache` (see `RiverBooks.OrderProcessingTests/Endpoints/FlushCache_Environment.cs`). The endpoint also returns `404 Not Found` outside the `Development` and `Testing` environments, and is left out of the Swagger description there, so it can't be used to wipe a production cache. (`Testing` is the environment FastEndpoints' test host runs in.)

Moving the operation into Infrastructure also made a second problem easy to fix. The original endpoint ran `FLUSHDB`, which StackExchange.Redis refuses unless the connection enables admin mode, so it never worked against the app's Redis. It would also have wiped everything in that database, not just addresses. `RedisOrderAddressCache` now prefixes its keys with `OrderProcessing:OrderAddress:` and `FlushAsync` deletes only keys with that prefix, which needs no admin rights. Because the change lives behind `IOrderAddressCache`, the endpoint didn't change at all.

## Deliberate Exceptions

Not every rule applies everywhere, and not every module needs four layers. These are deliberate choices, not oversights:

- **`ApplicationUser : IdentityUser`.** The Users domain entity derives from ASP.NET Core Identity's `IdentityUser`, so the domain depends on Identity. Splitting the domain user from the Identity user would add mapping code to every operation on the user and cart, and the course doesn't need that. For the same reason, the `UserEndpoints` that create users and log in (`Create`, `Login`) use Identity's `UserManager<ApplicationUser>` directly instead of going through a use case. The EF Core rules still apply: `IdentityUser` and `UserManager` live in `Microsoft.AspNetCore.Identity`, not `Microsoft.EntityFrameworkCore`, and everything EF-specific stays in `Data`.
- **Books, EmailSending and Reporting are flat.** They're small, and they show that a module doesn't have to be fully layered. Books still keeps `BookEndpoints` and `Integrations` out of `Data`, while EmailSending's and Reporting's configs only keep their feature folders apart. None of the three ban infrastructure libraries. EmailSending's endpoint, command handler and outbox processor use `IMongoCollection` directly; wrapping a module that's mostly one collection behind an abstraction would add ceremony without much benefit.
- **`TopSellingBooksReportService.ReachInSqlQuery`.** This Reporting query reads the Books and OrderProcessing tables directly with raw SQL. It's kept as a contrast with `DefaultSalesReportService`, which reads Reporting's own data, populated from integration events. Reaching into another module's tables couples the two modules' schemas; don't copy it.

When a flat module grows enough that its endpoints and data access start to tangle, give it layers and add the matching rules to its `config.nsdepcop`.
