using System.Runtime.InteropServices;
using Avalonia.Threading;
using Nibbles.Core.State;
using Passenger.Core;

namespace Nibbles.App.Crashes;

/// <summary>Where an error nothing expected goes: to <see cref="CrashLog"/>, and for one the window can live through (a
/// UI thread's, which an <c>async void</c> method's reaches, or a task's nobody awaited) to the window's status bar, which
/// goes on. An error that ends the process is logged as it does, and the next start says so.</summary>
internal static class CrashHandler
{
    /// <summary>The most errors one run writes: one that repeats on every frame must not fill the disk.</summary>
    private const int MostEntries = 50;

    private static int entries;

    /// <summary>A run's count begun again, for a test that reads what is written: the tests' one process is many runs.</summary>
    internal static void CountAfresh() => Interlocked.Exchange(ref entries, 0);

    /// <summary>What the window says of an error it goes on after; set once the window stands.</summary>
    public static Action<string>? Tell { get; set; }

    private static string Build => $"Nibbles {Product.Version}" + (Product.Commit is { } commit ? $" ({commit})" : string.Empty)
        + $", {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}";

    /// <summary>Takes the process's errors from the first moment of the app's start.</summary>
    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Record("an error no code caught", e.ExceptionObject as Exception ?? new InvalidOperationException(e.ExceptionObject?.ToString()), e.IsTerminating);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Record("a task no code awaited", e.Exception, endsProcess: false);
            e.SetObserved();
        };
        UnawaitedWork.Install((error, observedAt) => Record(observedAt, error, endsProcess: false));
    }

    /// <summary>Has the window go on after an error of the UI thread's (an <c>async void</c> method's reaches it), told in
    /// the status bar. Not for the tests' windows, whose failures must reach the test; the one test of this lets go.</summary>
    public static IDisposable GoOnAfterUiErrors(Action<string> tell)
    {
        Tell = tell;
        DispatcherUnhandledExceptionEventHandler handler = (_, e) =>
        {
            Record("the UI thread", e.Exception, endsProcess: false);
            e.Handled = true;
        };
        Dispatcher.UIThread.UnhandledException += handler;
        return new Release(() =>
        {
            Dispatcher.UIThread.UnhandledException -= handler;
            Tell = null;
        });
    }

    private sealed class Release(Action release) : IDisposable
    {
        public void Dispose() => release();
    }

    /// <summary>Writes the error down, and tells the window if it goes on.</summary>
    internal static void Record(string source, Exception error, bool endsProcess)
    {
        // A task's fault comes wrapped; the one error in it is what is told.
        if (error is AggregateException { InnerExceptions: [var only] })
        {
            error = only;
        }
        if (Interlocked.Increment(ref entries) <= MostEntries)
        {
            CrashLog.Write(Build, source, error, endsProcess);
        }
        if (!endsProcess && Tell is { } tell)
        {
            string words = $"Something went wrong ({error.GetType().Name}); the details are in {CrashLog.FileName}";
            if (Dispatcher.UIThread.CheckAccess())
            {
                tell(words);
            }
            else
            {
                Dispatcher.UIThread.Post(() => tell(words));
            }
        }
    }
}
