import { useState, useCallback } from 'react';
import { etlApi } from '../api/etlApi';
import type { EtlJobStartRequest, EtlJobStatusResponse } from '../types/etl';
import { useSignalR } from './useSignalR';

export function useEtlJob() {
  const [jobId, setJobId] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [jobDetails, setJobDetails] = useState<EtlJobStatusResponse | null>(null);

  const { connectionState, progress } = useSignalR(jobId);

  const startJob = useCallback(async (request: EtlJobStartRequest) => {
    setIsLoading(true);
    setError(null);
    try {
      const { jobId: newJobId } = await etlApi.startJob(request);
      setJobId(newJobId);
      // Opcional: já carregar os detalhes do job via GET
      const details = await etlApi.getJobStatus(newJobId);
      setJobDetails(details);
    } catch (err: any) {
      setError(err.response?.data?.title || err.message || 'Error starting job');
    } finally {
      setIsLoading(false);
    }
  }, []);

  return {
    jobId,
    isLoading,
    error,
    startJob,
    connectionState,
    progress,
    jobDetails
  };
}
