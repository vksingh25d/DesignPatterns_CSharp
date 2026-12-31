# DesignPatterns_CSharp

A runnable catalog of **46 design patterns in C# (.NET 8)**: all 23 Gang of Four patterns plus
architectural (CQRS, Event Sourcing, …), resilience (Circuit Breaker, Retry, …) and distributed-systems
(Saga, Transactional Outbox, …) patterns.

Every pattern lives in a single file containing a realistic implementation and an `IPatternDemo`
that prints what the pattern does. Everything is hand-written with no third-party runtime
dependencies, so the mechanics are visible (in production you would usually reach for libraries such
as Polly, MediatR, MassTransit or `Microsoft.Extensions.DependencyInjection`).

## Getting started

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet build
dotnet test

# list all patterns
dotnet run --project src/DesignPatterns.Runner -- list

# run one pattern (name is case- and punctuation-insensitive)
dotnet run --project src/DesignPatterns.Runner -- run "circuit breaker"
dotnet run --project src/DesignPatterns.Runner -- run saga-orchestration

# run every demo
dotnet run --project src/DesignPatterns.Runner -- run all
```

## Layout

```
src/DesignPatterns/            class library, one folder per category, one file per pattern
  Abstractions/                IPatternDemo + PatternCatalog (reflection-based discovery)
  Creational/ Structural/ Behavioral/ Architectural/ Resilience/ Distributed/
src/DesignPatterns.Runner/     console app: list / run <pattern> / run all
tests/DesignPatterns.Tests/    xUnit tests (catalog completeness, every demo runs, pattern behaviour)
```

To add a pattern, create a class implementing `IPatternDemo` in the library; the catalog, runner and
the "every demo runs" test pick it up automatically.

## Catalog

### Creational (6)

| Pattern | GoF | Intent |
|---|---|---|
| [Abstract Factory](src/DesignPatterns/Creational/AbstractFactory.cs) | ✔ | Provide an interface for creating families of related objects without specifying their concrete classes. |
| [Builder](src/DesignPatterns/Creational/Builder.cs) | ✔ | Separate the construction of a complex object from its representation. |
| [Factory Method](src/DesignPatterns/Creational/FactoryMethod.cs) | ✔ | Define an interface for creating an object, but let subclasses decide which class to instantiate. |
| [Object Pool](src/DesignPatterns/Creational/ObjectPool.cs) |  | Reuse a set of initialised objects instead of allocating and destroying them on demand. |
| [Prototype](src/DesignPatterns/Creational/Prototype.cs) | ✔ | Create new objects by copying a prototypical instance. |
| [Singleton](src/DesignPatterns/Creational/Singleton.cs) | ✔ | Ensure a class has only one instance and provide a global point of access to it. |

### Structural (7)

| Pattern | GoF | Intent |
|---|---|---|
| [Adapter](src/DesignPatterns/Structural/Adapter.cs) | ✔ | Convert the interface of a class into another interface clients expect. |
| [Bridge](src/DesignPatterns/Structural/Bridge.cs) | ✔ | Decouple an abstraction from its implementation so that the two can vary independently. |
| [Composite](src/DesignPatterns/Structural/Composite.cs) | ✔ | Compose objects into tree structures and let clients treat individual objects and compositions uniformly. |
| [Decorator](src/DesignPatterns/Structural/Decorator.cs) | ✔ | Attach additional responsibilities to an object dynamically, as a flexible alternative to subclassing. |
| [Facade](src/DesignPatterns/Structural/Facade.cs) | ✔ | Provide a unified, higher-level interface to a set of interfaces in a subsystem. |
| [Flyweight](src/DesignPatterns/Structural/Flyweight.cs) | ✔ | Use sharing to support large numbers of fine-grained objects efficiently. |
| [Proxy](src/DesignPatterns/Structural/Proxy.cs) | ✔ | Provide a surrogate or placeholder for another object to control access to it. |

### Behavioral (12)

| Pattern | GoF | Intent |
|---|---|---|
| [Chain of Responsibility](src/DesignPatterns/Behavioral/ChainOfResponsibility.cs) | ✔ | Pass a request along a chain of handlers until one of them handles it. |
| [Command](src/DesignPatterns/Behavioral/Command.cs) | ✔ | Encapsulate a request as an object, allowing queuing, logging and undoable operations. |
| [Interpreter](src/DesignPatterns/Behavioral/Interpreter.cs) | ✔ | Define a grammar for a simple language and an interpreter that evaluates sentences in it. |
| [Iterator](src/DesignPatterns/Behavioral/Iterator.cs) | ✔ | Access the elements of an aggregate sequentially without exposing its underlying representation. |
| [Mediator](src/DesignPatterns/Behavioral/Mediator.cs) | ✔ | Define an object that encapsulates how a set of objects interact, promoting loose coupling. |
| [Memento](src/DesignPatterns/Behavioral/Memento.cs) | ✔ | Capture and externalise an object's internal state so it can be restored later, without violating encapsulation. |
| [Null Object](src/DesignPatterns/Behavioral/NullObject.cs) |  | Provide a do-nothing object with the expected interface instead of using null references. |
| [Observer](src/DesignPatterns/Behavioral/Observer.cs) | ✔ | Define a one-to-many dependency so that when one object changes state, all dependents are notified. |
| [State](src/DesignPatterns/Behavioral/State.cs) | ✔ | Allow an object to alter its behaviour when its internal state changes. |
| [Strategy](src/DesignPatterns/Behavioral/Strategy.cs) | ✔ | Define a family of algorithms, encapsulate each one, and make them interchangeable. |
| [Template Method](src/DesignPatterns/Behavioral/TemplateMethod.cs) | ✔ | Define the skeleton of an algorithm, deferring some steps to subclasses. |
| [Visitor](src/DesignPatterns/Behavioral/Visitor.cs) | ✔ | Represent an operation to be performed on the elements of an object structure without changing their classes. |

### Architectural (9)

| Pattern | GoF | Intent |
|---|---|---|
| [API Gateway](src/DesignPatterns/Architectural/ApiGateway.cs) |  | Provide a single entry point that routes, secures and aggregates requests to multiple back-end services. |
| [Anti-Corruption Layer](src/DesignPatterns/Architectural/AntiCorruptionLayer.cs) |  | Isolate a domain model from a legacy or external system by translating between their models. |
| [CQRS](src/DesignPatterns/Architectural/Cqrs.cs) |  | Separate the model that changes state (commands) from the model that reads state (queries). |
| [Dependency Injection](src/DesignPatterns/Architectural/DependencyInjection.cs) |  | Supply an object's dependencies from the outside instead of having it construct them itself. |
| [Event Sourcing](src/DesignPatterns/Architectural/EventSourcing.cs) |  | Persist state as an append-only sequence of events and rebuild current state by replaying them. |
| [Repository](src/DesignPatterns/Architectural/Repository.cs) |  | Mediate between the domain and data mapping layers using a collection-like interface for domain objects. |
| [Specification](src/DesignPatterns/Architectural/Specification.cs) |  | Encapsulate business rules as composable, reusable predicate objects. |
| [Strangler Fig](src/DesignPatterns/Architectural/StranglerFig.cs) |  | Incrementally migrate a legacy system by routing features to new services until the old system can be retired. |
| [Unit of Work](src/DesignPatterns/Architectural/UnitOfWork.cs) |  | Maintain a list of objects affected by a business transaction and coordinate writing out the changes atomically. |

### Resilience (6)

| Pattern | GoF | Intent |
|---|---|---|
| [Bulkhead](src/DesignPatterns/Resilience/Bulkhead.cs) |  | Isolate resources per dependency so a failure or overload in one cannot sink the whole system. |
| [Circuit Breaker](src/DesignPatterns/Resilience/CircuitBreaker.cs) |  | Stop calling a failing dependency for a while so it can recover, failing fast instead. |
| [Fallback](src/DesignPatterns/Resilience/Fallback.cs) |  | Provide an alternative result (cached, default or degraded) when an operation fails. |
| [Rate Limiter](src/DesignPatterns/Resilience/RateLimiter.cs) |  | Control the rate of requests a client may make so that a service is not overwhelmed (throttling). |
| [Retry](src/DesignPatterns/Resilience/Retry.cs) |  | Transparently retry an operation that failed for a transient reason, backing off between attempts. |
| [Timeout](src/DesignPatterns/Resilience/Timeout.cs) |  | Bound how long a caller waits for a response so slow dependencies cannot tie up resources indefinitely. |

### Distributed (6)

| Pattern | GoF | Intent |
|---|---|---|
| [Cache-Aside](src/DesignPatterns/Distributed/CacheAside.cs) |  | Load data into a cache on demand from the data store, and invalidate it when the data changes. |
| [Idempotent Consumer](src/DesignPatterns/Distributed/IdempotentConsumer.cs) |  | Make message handling safe to repeat by detecting and discarding duplicate deliveries. |
| [Publish-Subscribe](src/DesignPatterns/Distributed/PublishSubscribe.cs) |  | Let senders broadcast messages to topics without knowing which receivers, if any, are subscribed. |
| [Saga (Choreography)](src/DesignPatterns/Distributed/SagaChoreography.cs) |  | Coordinate a distributed transaction through events: each service reacts and publishes the next event, including compensations. |
| [Saga (Orchestration)](src/DesignPatterns/Distributed/SagaOrchestration.cs) |  | Manage a distributed transaction as a sequence of local transactions coordinated by a central orchestrator, with compensations on failure. |
| [Transactional Outbox](src/DesignPatterns/Distributed/TransactionalOutbox.cs) |  | Reliably publish events by storing them in the same transaction as the state change, then relaying them asynchronously. |
