using Beskar.Markdown.StressTests.Datasets;

namespace Beskar.Markdown.StressTests.Workloads;

public interface IStressWorkload
{
   public string Id { get; }
   public string DisplayName { get; }
   public string OutputEncodingLabel { get; }
   public string Description { get; }
   public bool HasRenderedOutput { get; }

   public IWorkloadWorkerState CreateWorkerState(StressDataset dataset);

   public int Execute(string markdown, IWorkloadWorkerState state, ref long checksum);
}
