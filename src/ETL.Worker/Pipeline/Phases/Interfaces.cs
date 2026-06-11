namespace ETL.Worker.Pipeline.Phases;

public interface IDataExtractor
{
    Task<string> ExtractAsync(Guid jobId, string sourceFilePath, int recordCount, CancellationToken cancellationToken);
}

public interface IDataTransformer
{
    Task<string> TransformAsync(Guid jobId, string extractedFilePath, int recordCount, int batchSize, CancellationToken cancellationToken);
}

public interface IDataLoader
{
    Task LoadAsync(Guid jobId, string transformedFilePath, int recordCount, string targetDatabase, CancellationToken cancellationToken);
}
