namespace ETL.Worker.Pipeline.Phases;

public interface IDataExtractor
{
    Task ExtractAsync(Guid jobId, int recordCount, CancellationToken cancellationToken);
}

public interface IDataTransformer
{
    Task TransformAsync(Guid jobId, int recordCount, int batchSize, CancellationToken cancellationToken);
}

public interface IDataLoader
{
    Task LoadAsync(Guid jobId, int recordCount, string targetDatabase, CancellationToken cancellationToken);
}
