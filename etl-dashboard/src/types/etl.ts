export type EtlJobStatus = 
  | 'Queued'
  | 'Extracting'
  | 'Transforming'
  | 'Loading'
  | 'Completed'
  | 'Failed'
  | 'PartiallyFailed';

export interface EtlJobStartRequest {
  targetDatabase: string;
  recordCount: number;
  batchSize: number;
}

export interface EtlProgressEvent {
  jobId: string;
  status: EtlJobStatus;
  progressPercent: number;
  processedRecords: number;
  totalRecords: number;
  currentBatch: number;
  totalBatches: number;
  elapsedMs: number;
  estimatedRemainingMs: number | null;
  errorMessage: string | null;
}

export interface EtlJobStatusResponse {
  jobId: string;
  targetDatabase: string;
  recordCount: number;
  batchSize: number;
  status: EtlJobStatus;
  createdAt: string;
  updatedAt: string;
  completedAt: string | null;
  events: EtlJobEventResponse[];
}

export interface EtlJobEventResponse {
  status: EtlJobStatus;
  progressPercent: number;
  processedRecords: number;
  elapsedMs: number;
  errorMessage: string | null;
  recordedAt: string;
}
