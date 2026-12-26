using CyberAus.Assurance.Verification;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Verification;

/// <summary>
/// Tests for the bounded waits in <see cref="Condition"/>.
/// </summary>
/// <remarks>
/// What is checked: immediate success without sleep, eventual success
/// returning the first satisfying observation with no extra fetch, timeout
/// with last-state diagnostics, cancellation, unwrapped observer exception
/// propagation and argument validation, all under simulated time
/// (T018, FR03, V03). Why it exists: waiting must distinguish a satisfied
/// condition, an expiry and a cancellation, and must not fetch a second
/// value after the satisfying observation. Verification method: a
/// <see cref="FakeTimeProvider"/> is advanced in a bounded loop until the
/// wait completes. Expected outcome: each outcome remains distinguishable
/// and the returned value is exactly the first satisfying observation.
/// Failure impact: a wait that re-fetches or swallows an observer error
/// could certify a state that was never observed. Corrective action: fix
/// the loop so it returns the satisfying observation and propagates
/// observer exceptions unchanged.
/// </remarks>
[Trait("Requirement", "FR03")]
[Trait("Category", "Verification")]
[Trait("TestType", "Unit")]
[Trait("Component", "Condition")]
[Trait("Platform", "SimulatedTime")]
public sealed class ConditionTests
{
    /// <summary>
    /// Advances simulated time in bounded steps until <paramref name="task"/>
    /// completes, so a wait driven by a <see cref="FakeTimeProvider"/> can
    /// be observed without real waiting.
    /// </summary>
    /// <param name="clock">Simulated clock to advance.</param>
    /// <param name="task">Wait task to drive to completion.</param>
    /// <param name="step">Simulated time advanced per iteration.</param>
    /// <returns>The completed task.</returns>
    private static async Task<T> DriveAsync<T>(FakeTimeProvider clock, Task<T> task, TimeSpan step)
    {
        for (int attempt = 0; attempt < 1000 && !task.IsCompleted; attempt++)
        {
            clock.Advance(step);
            await Task.Delay(5).ConfigureAwait(false);
        }

        task.IsCompleted.ShouldBeTrue("The wait must complete once simulated time reaches its bound.");
        return await task.ConfigureAwait(false);
    }

    /// <summary>
    /// Advances simulated time in bounded steps until <paramref name="task"/>
    /// completes, so a wait driven by a <see cref="FakeTimeProvider"/> can
    /// be observed without real waiting.
    /// </summary>
    /// <param name="clock">Simulated clock to advance.</param>
    /// <param name="task">Wait task to drive to completion.</param>
    /// <param name="step">Simulated time advanced per iteration.</param>
    /// <returns>The completed task.</returns>
    private static async Task DriveAsync(FakeTimeProvider clock, Task task, TimeSpan step)
    {
        for (int attempt = 0; attempt < 1000 && !task.IsCompleted; attempt++)
        {
            clock.Advance(step);
            await Task.Delay(5).ConfigureAwait(false);
        }

        task.IsCompleted.ShouldBeTrue("The wait must complete once simulated time reaches its bound.");
        await task.ConfigureAwait(false);
    }

    /// <summary>
    /// Checks that an already-satisfied boolean predicate completes
    /// immediately, with exactly one evaluation and no simulated time spent.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03 (US3 scenario 1). Method: wait
    /// with a predicate true on first evaluation under a fake clock.
    /// Expected outcome: completion with one evaluation and the clock
    /// unchanged. Failure impact: an initial sleep would slow every wait
    /// and mask already-satisfied states. Corrective action: evaluate
    /// immediately before any delay.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_immediate_success_evaluates_once_without_sleep()
    {
        // Arrange.
        var clock = new FakeTimeProvider();
        DateTimeOffset start = clock.GetUtcNow();
        int evaluations = 0;

        // Act.
        await Condition.WaitAsync(
            _ => { evaluations++; return Task.FromResult(true); },
            timeout: TimeSpan.FromSeconds(10),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock);

        // Assert.
        evaluations.ShouldBe(1, "An immediately satisfied predicate must be evaluated exactly once.");
        clock.GetUtcNow().ShouldBe(start, "No simulated time may pass when the first evaluation satisfies the wait.");
    }

    /// <summary>
    /// Checks that an eventually satisfied boolean predicate completes
    /// after simulated intervals.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: predicate returns true
    /// on the third evaluation under a fake clock. Expected outcome:
    /// completion after three evaluations. Failure impact: polling would
    /// stop early or never observe the transition. Corrective action:
    /// re-evaluate at each interval until satisfied or expired.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_eventual_success_polls_until_satisfied()
    {
        // Arrange.
        var clock = new FakeTimeProvider();
        int evaluations = 0;

        // Act.
        Task wait = Condition.WaitAsync(
            _ => { evaluations++; return Task.FromResult(evaluations >= 3); },
            timeout: TimeSpan.FromSeconds(10),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock);
        await DriveAsync(clock, wait, TimeSpan.FromSeconds(1));

        // Assert.
        evaluations.ShouldBe(3, "The wait must poll until the third evaluation satisfies the predicate.");
    }

    /// <summary>
    /// Checks that the generic wait returns the first satisfying
    /// observation and performs no extra fetch afterwards.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03 (US3 scenario 2, SC03). Method:
    /// observations 1, 2, 3 with predicate <c>x &gt;= 3</c>; a fourth
    /// fetch would return 4, also satisfying. Expected outcome: the
    /// returned value is 3 and the observer was called exactly three times.
    /// Failure impact: re-fetching could return a different, later state
    /// than the one that satisfied the wait. Corrective action: return the
    /// satisfying observation directly.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_generic_returns_first_satisfying_observation_without_extra_fetch()
    {
        // Arrange.
        var clock = new FakeTimeProvider();
        int observations = 0;

        // Act.
        Task<int> wait = Condition.WaitAsync<int>(
            _ => { observations++; return Task.FromResult(observations); },
            value => value >= 3,
            timeout: TimeSpan.FromSeconds(10),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock);
        int result = await DriveAsync(clock, wait, TimeSpan.FromSeconds(1));

        // Assert.
        result.ShouldBe(3, "The first satisfying observation must be returned.");
        observations.ShouldBe(3, "No extra fetch may occur after the satisfying observation.");
    }

    /// <summary>
    /// Checks that a boolean wait expiring raises <see cref="TimeoutException"/>
    /// naming the timeout and the last predicate result.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03 (US3 scenario 3). Method: a
    /// predicate that never holds, timeout 3 seconds, interval 1 second.
    /// Expected outcome: TimeoutException whose message names the timeout
    /// and the last observed predicate result. Failure impact: an expiry
    /// indistinguishable from failure would hide the last known state.
    /// Corrective action: include safe last-state diagnostics in the
    /// timeout exception.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_timeout_reports_timeout_and_last_state()
    {
        // Arrange.
        var clock = new FakeTimeProvider();

        // Act.
        Task wait = Condition.WaitAsync(
            _ => Task.FromResult(false),
            timeout: TimeSpan.FromSeconds(3),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock);

        // Assert.
        TimeoutException exception = await Should.ThrowAsync<TimeoutException>(async () => await DriveAsync(clock, wait, TimeSpan.FromSeconds(1)));
        exception.Message.ShouldContain("00:00:03", Case.Sensitive, "The timeout message must name the configured timeout.");
        exception.Message.ShouldContain("False", Case.Sensitive, "The timeout message must describe the last predicate result.");
    }

    /// <summary>
    /// Checks that a generic wait expiring raises <see cref="TimeoutException"/>
    /// naming the timeout, the observation type and the last observed value.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: observations 1, 2, 3
    /// with an unsatisfiable predicate, timeout 2 seconds, interval 1
    /// second. Expected outcome: TimeoutException describing the last
    /// observed value. Failure impact: the caller could not tell what was
    /// last seen when the wait expired. Corrective action: include the
    /// observation type and value in the timeout diagnostics.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_generic_timeout_reports_last_observation()
    {
        // Arrange.
        var clock = new FakeTimeProvider();
        int observations = 0;

        // Act.
        Task<int> wait = Condition.WaitAsync<int>(
            _ => { observations++; return Task.FromResult(observations); },
            _ => false,
            timeout: TimeSpan.FromSeconds(2),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock);

        // Assert.
        TimeoutException exception = await Should.ThrowAsync<TimeoutException>(async () => await DriveAsync(clock, wait, TimeSpan.FromSeconds(1)));
        exception.Message.ShouldContain("00:00:02", Case.Sensitive, "The timeout message must name the configured timeout.");
        exception.Message.ShouldContain("Int32", Case.Sensitive, "The timeout message must name the observation type.");
        exception.Message.ShouldContain("3", Case.Sensitive, "The timeout message must describe the last observed value.");
    }

    /// <summary>
    /// Checks that a pre-cancelled token raises
    /// <see cref="OperationCanceledException"/> without evaluating the
    /// predicate.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: wait with an already
    /// cancelled token. Expected outcome: OperationCanceledException and
    /// zero evaluations. Failure impact: an evaluation after cancellation
    /// could observe a state the caller no longer wants. Corrective
    /// action: honour cancellation before the first evaluation.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_pre_cancelled_token_cancels_without_evaluating()
    {
        // Arrange.
        int evaluations = 0;
        using var source = new CancellationTokenSource();
        source.Cancel();

        // Act / Assert.
        await Should.ThrowAsync<OperationCanceledException>(async () => await Condition.WaitAsync(
            _ => { evaluations++; return Task.FromResult(true); },
            timeout: TimeSpan.FromSeconds(10),
            interval: TimeSpan.FromSeconds(1),
            cancellationToken: source.Token));
        evaluations.ShouldBe(0, "A pre-cancelled wait must not evaluate the predicate.");
    }

    /// <summary>
    /// Checks that cancelling during a wait raises
    /// <see cref="OperationCanceledException"/> distinct from a timeout.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: start a wait with a
    /// long timeout under a fake clock, cancel the token, then drive
    /// simulated time. Expected outcome: OperationCanceledException.
    /// Failure impact: cancellation reported as timeout would misstate why
    /// the wait ended. Corrective action: let cancellation interrupt the
    /// delay and propagate as OperationCanceledException.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_cancel_during_wait_raises_OperationCanceledException()
    {
        // Arrange.
        var clock = new FakeTimeProvider();
        using var source = new CancellationTokenSource();

        // Act.
        Task wait = Condition.WaitAsync(
            _ => Task.FromResult(false),
            timeout: TimeSpan.FromSeconds(30),
            interval: TimeSpan.FromSeconds(1),
            timeProvider: clock,
            cancellationToken: source.Token);
        source.Cancel();

        // Assert.
        await Should.ThrowAsync<OperationCanceledException>(async () => await DriveAsync(clock, wait, TimeSpan.FromSeconds(1)));
    }

    /// <summary>
    /// Checks that an observer exception propagates unwrapped and is not
    /// retried as a later success.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03 (constitution III). Method: a
    /// predicate that throws on first evaluation. Expected outcome: the
    /// original InvalidOperationException propagates with exactly one
    /// evaluation. Failure impact: hiding dependency failures behind
    /// retries would mask real observation errors. Corrective action:
    /// propagate observer exceptions unchanged.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_bool_observer_exception_propagates_unwrapped()
    {
        // Arrange.
        int evaluations = 0;

        // Act / Assert.
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(async () => await Condition.WaitAsync(
            _ => { evaluations++; throw new InvalidOperationException("observer failed"); },
            timeout: TimeSpan.FromSeconds(10),
            interval: TimeSpan.FromSeconds(1)));
        exception.Message.ShouldBe("observer failed", "The original observer exception must propagate unchanged.");
        evaluations.ShouldBe(1, "An observer exception must not be retried.");
    }

    /// <summary>
    /// Checks that a negative timeout or a non-positive interval throws
    /// <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: wait with each invalid
    /// bound. Expected outcome: ArgumentOutOfRangeException. Failure
    /// impact: a negative bound or zero interval would spin or expire
    /// unpredictably. Corrective action: validate the bounds at the
    /// boundary.
    /// </remarks>
    /// <param name="timeout">Timeout under test.</param>
    /// <param name="interval">Interval under test.</param>
    [Theory]
    [InlineData(-1, 1000)]
    [InlineData(1000, 0)]
    [InlineData(1000, -1)]
    public async Task WaitAsync_with_invalid_bounds_throws_ArgumentOutOfRangeException(long timeoutMilliseconds, long intervalMilliseconds)
    {
        // Arrange.
        var timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds);
        var interval = TimeSpan.FromMilliseconds(intervalMilliseconds);

        // Act / Assert.
        await Should.ThrowAsync<ArgumentOutOfRangeException>(async () => await Condition.WaitAsync(
            _ => Task.FromResult(true), timeout, interval));
    }

    /// <summary>
    /// Checks that a null predicate or observer throws
    /// <see cref="ArgumentNullException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR03 / V03. Method: wait with a null
    /// predicate or observer. Expected outcome: ArgumentNullException.
    /// Failure impact: a null would fail later as a confusing error.
    /// Corrective action: validate delegates at the boundary.
    /// </remarks>
    [Fact]
    public async Task WaitAsync_with_null_delegate_throws_ArgumentNullException()
    {
        // Act / Assert.
        await Should.ThrowAsync<ArgumentNullException>(async () => await Condition.WaitAsync(
            null!, timeout: TimeSpan.FromSeconds(1), interval: TimeSpan.FromSeconds(1)));
        await Should.ThrowAsync<ArgumentNullException>(async () => await Condition.WaitAsync<int>(
            null!, _ => true, timeout: TimeSpan.FromSeconds(1), interval: TimeSpan.FromSeconds(1)));
    }
}
