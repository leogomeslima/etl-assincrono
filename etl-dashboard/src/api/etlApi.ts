import axios from 'axios';
import type { EtlJobStartRequest, EtlJobStatusResponse } from '../types/etl';

const API_BASE_URL = 'http://localhost:5000/api/etl';

export const etlApi = {
  startJob: async (request: EtlJobStartRequest): Promise<{ jobId: string }> => {
    const response = await axios.post(`${API_BASE_URL}/jobs`, request);
    return response.data;
  },

  getJobStatus: async (jobId: string): Promise<EtlJobStatusResponse> => {
    const response = await axios.get(`${API_BASE_URL}/jobs/${jobId}`);
    return response.data;
  }
};
