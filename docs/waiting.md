# Waiting for an observable transition

`CyberAus.Assurance.Verification.Condition` provides two bounded waits.
No base class library facility offers a predicate-based wait that returns
the first satisfying observation with cancellation and timeout diagnostics
(`Task.Delay` is a primitive and `PeriodicTimer` is not predicate-based),
so the helper is implemented in the library.

## Boolean wait

Use `Condition.WaitAsync(predicate, timeout, interval, ...)` when only
satisfaction matters. The predicate is evaluated immediately, then at each
interval, until it returns `true` or the timeout expires.

```csharp
await Condition.WaitAsync(
    async ct => await IsReadyAsync(ct),
    timeout: TimeSpan.FromSeconds(30),
    interval: TimeSpan.FromSeconds(1));
```

## Observation-returning wait

Use `Condition.WaitAsync(observe, predicate, timeout, interval, ...)` when
the satisfying observation itself is needed. The first observation that
satisfies the predicate is returned without re-fetching, so a transient
state is never replaced by a later value.

```csharp
string status = await Condition.WaitAsync(
    async ct => await FetchStatusAsync(ct),
    status => status == "Ready",
    timeout: TimeSpan.FromSeconds(30),
    interval: TimeSpan.FromSeconds(1));
```

## Outcomes

- Satisfaction completes the wait normally.
- Expiry raises `TimeoutException` naming the timeout and a safe
  description of the last observed state (last predicate result for the
  boolean overload; observation type and value for the generic overload).
- Cancellation raises `OperationCanceledException`.
- Observer exceptions propagate unwrapped; they are never retried as a
  later success.

## Deterministic time

Pass a `TimeProvider` (for example `FakeTimeProvider` in tests) before the
final `CancellationToken` to drive the wait with simulated time. When no
provider is supplied, the system clock is used. A `timeout` below zero or
an `interval` that is not positive throws `ArgumentOutOfRangeException`.
