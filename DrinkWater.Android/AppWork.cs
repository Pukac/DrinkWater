namespace DrinkWater.Android;

internal static class AppWork
{
    // Order state changes and their Android side effects across activities and receivers.
    private static readonly TaskScheduler StateQueue =
        new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, maxConcurrencyLevel: 1).ExclusiveScheduler;

    public static Task<T> Run<T>(Func<T> work) =>
        Task.Factory.StartNew(() =>
        {
            AppLanguage.ApplyThreadCulture();
            return work();
        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, StateQueue);

    public static Task Run(Action work) =>
        Task.Factory.StartNew(() =>
        {
            AppLanguage.ApplyThreadCulture();
            work();
        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, StateQueue);
}
