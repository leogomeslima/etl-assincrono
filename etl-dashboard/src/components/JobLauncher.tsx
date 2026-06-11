import React, { useState } from 'react';
import type { EtlJobStartRequest } from '../types/etl';
import { Play } from 'lucide-react';

interface JobLauncherProps {
  onStart: (request: EtlJobStartRequest) => void;
  disabled: boolean;
}

export const JobLauncher: React.FC<JobLauncherProps> = ({ onStart, disabled }) => {
  const [targetDatabase, setTargetDatabase] = useState('PostgreSQL');
  const [recordCount, setRecordCount] = useState(10000);
  const [batchSize, setBatchSize] = useState(1000);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (recordCount < 100 || recordCount > 1000000) return;
    if (batchSize < 10 || batchSize > 10000) return;
    
    onStart({ targetDatabase, recordCount, batchSize });
  };

  return (
    <div className="bg-white p-6 rounded-lg shadow-sm border border-gray-200">
      <h2 className="text-xl font-semibold mb-4 text-gray-800">Novo Job ETL</h2>
      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <label className="block text-sm font-medium text-gray-700">Banco de Dados Destino</label>
          <select 
            value={targetDatabase} 
            onChange={(e) => setTargetDatabase(e.target.value)}
            disabled={disabled}
            className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 sm:text-sm p-2 border"
          >
            <option value="PostgreSQL">PostgreSQL</option>
            <option value="MySQL">MySQL</option>
            <option value="SQLServer">SQL Server</option>
          </select>
        </div>
        
        <div className="grid grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-gray-700">Qtd. Registros</label>
            <input 
              type="number" 
              min={100} max={1000000}
              value={recordCount}
              onChange={(e) => setRecordCount(parseInt(e.target.value))}
              disabled={disabled}
              className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 sm:text-sm p-2 border"
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-gray-700">Tamanho do Lote</label>
            <input 
              type="number" 
              min={10} max={10000}
              value={batchSize}
              onChange={(e) => setBatchSize(parseInt(e.target.value))}
              disabled={disabled}
              className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 sm:text-sm p-2 border"
            />
          </div>
        </div>

        <button
          type="submit"
          disabled={disabled}
          className="w-full flex justify-center items-center py-2 px-4 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-blue-600 hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-blue-500 disabled:opacity-50 disabled:cursor-not-allowed"
        >
          <Play className="w-4 h-4 mr-2" />
          Iniciar Pipeline ETL
        </button>
      </form>
    </div>
  );
};
