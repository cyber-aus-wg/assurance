namespace CyberAus.Assurance.Verification;

/// <summary>
/// Provides bounded waiting for an observable state change.
/// </summary>
/// <remarks>
/// Evaluation is immediate: the predicate or observer runs before any delay.
/// The first satisfying observation is returned without re-fetching.
/// Observer exceptions propagate unwrapped. Cancellation raises
/// <see cref="OperationCanceledException"/> and expiry raises
/// <see cref="TimeoutException"/> naming the timeout and a safe description
/// of the last observed state. Supply a <see cref="TimeProvider"/> for
/// deterministic boundaries; the system clock is used when none is supplied.
/// </remarks>
public static class Condition
{
    /// <summary>
    /// Waits until the supplied predicate reports a satisfied condition.
    /// </summary>
    /// <param name="predicate">Asynchronous predicate evaluated immediately and then at each interval.</param>
    /// <param name="timeout">Maximum time to wait before raising a timeout.</param>
    /// <param name="interval">Delay between evaluations.</param>
    /// <param name="timeProvider">Clock used for timing; the system clock when null.</param>
    /// <param name="cancellationToken">Token that cancels the wait.</param>
    /// <returns>A task that completes when the predicate is satisfied.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is negative or <paramref name="interval"/> is not positive.</exception>
    /// <exception cref="TimeoutException">The timeout expires before the predicate is satisfied.</exception>
    /// <exception cref="OperationCanceledException">The wait is cancelled.</exception>
    public static async Task WaitAsync(
        Func<CancellationToken, Task<bool>> predicate,
        TimeSpan timeout,
        TimeSpan interval,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ValidateBounds(timeout, interval);
        TimeProvider clock = timeProvider ?? TimeProvider.System;
        DateTimeOffset deadline = clock.GetUtcNow() + timeout;
        bool lastResult = false;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lastResult = await predicate(cancellationToken).ConfigureAwait(false);
            if (lastResult)
            {
                return;
            }

            DateTimeOffset now = clock.GetUtcNow();
            if (now >= deadline)
            {
                throw new TimeoutException(
                    $"Condition was not satisfied within timeout {timeout}. Last predicate result: {lastResult}.");
            }

            TimeSpan remaining = deadline - now;
            await DelayAsync(clock, remaining < interval ? remaining : interval, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Waits until an observation satisfies the supplied predicate and returns that observation.
    /// </summary>
    /// <typeparam name="T">The type of observation returned by <paramref name="observe"/>.</typeparam>
    /// <param name="observe">Asynchronous observation source evaluated immediately and then at each interval.</param>
    /// <param name="predicate">Predicate applied to each observation.</param>
    /// <param name="timeout">Maximum time to wait before raising a timeout.</param>
    /// <param name="interval">Delay between observations.</param>
    /// <param name="timeProvider">Clock used for timing; the system clock when null.</param>
    /// <param name="cancellationToken">Token that cancels the wait.</param>
    /// <returns>A task holding the first satisfying observation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="observe"/> or <paramref name="predicate"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is negative or <paramref name="interval"/> is not positive.</exception>
    /// <exception cref="TimeoutException">The timeout expires before an observation satisfies the predicate.</exception>
    /// <exception cref="OperationCanceledException">The wait is cancelled.</exception>
    public static async Task<T> WaitAsync<T>(
        Func<CancellationToken, Task<T>> observe,
        Func<T, bool> predicate,
        TimeSpan timeout,
        TimeSpan interval,
        TimeProvider? timeProvider = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(observe);
        ArgumentNullException.ThrowIfNull(predicate);
        ValidateBounds(timeout, interval);
        TimeProvider clock = timeProvider ?? TimeProvider.System;
        DateTimeOffset deadline = clock.GetUtcNow() + timeout;
        T? lastObservation = default;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lastObservation = await observe(cancellationToken).ConfigureAwait(false);
            if (predicate(lastObservation!))
            {
                return lastObservation!;
            }

            DateTimeOffset now = clock.GetUtcNow();
            if (now >= deadline)
            {
                throw new TimeoutException(
                    $"Condition was not satisfied within timeout {timeout}. Last observed state: type {typeof(T).Name}, value {lastObservation?.ToString() ?? "<null>"}.");
            }

            TimeSpan remaining = deadline - now;
            await DelayAsync(clock, remaining < interval ? remaining : interval, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Delays for <paramref name="delay"/> using the supplied clock.
    /// </summary>
    /// <param name="clock">Clock that drives the delay.</param>
    /// <param name="delay">Delay duration.</param>
    /// <param name="cancellationToken">Token that cancels the delay.</param>
    /// <returns>A task that completes when the delay elapses or is cancelled.</returns>
    private static async Task DelayAsync(TimeProvider clock, TimeSpan delay, CancellationToken cancellationToken)
    {
        if (delay <= TimeSpan.Zero)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration registration =
            cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        using ITimer timer = clock.CreateTimer(_ => completion.TrySetResult(), null, delay, Timeout.InfiniteTimeSpan);
        await completion.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Validates the timeout and interval bounds shared by both waits.
    /// </summary>
    /// <param name="timeout">Timeout to validate.</param>
    /// <param name="interval">Interval to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is negative or <paramref name="interval"/> is not positive.</exception>
    private static void ValidateBounds(TimeSpan timeout, TimeSpan interval)
    {
        if (timeout < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "The timeout must not be negative.");
        }

        if (interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval must be positive.");
        }
    }
}
