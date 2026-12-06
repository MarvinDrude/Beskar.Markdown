namespace Beskar.Markdown.StressTests.Workloads;

public interface IWorkloadWorkerState : IDisposable
{
}

internal sealed class NoOpWorkerState : IWorkloadWorkerState
{
   public static readonly NoOpWorkerState Instance = new();

   private NoOpWorkerState()
   {
   }

   public void Dispose()
   {
   }
}
