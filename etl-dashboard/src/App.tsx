
import { JobLauncher } from './components/JobLauncher';
import { ProgressBar } from './components/ProgressBar';
import { BatchMetrics } from './components/BatchMetrics';
import { StatusBadge } from './components/StatusBadge';
import { useEtlJob } from './hooks/useEtlJob';
import { Database } from 'lucide-react';

function App() {
  const { startJob, isLoading, error, jobId, connectionState, progress, jobDetails } = useEtlJob();

  // Calcula o status de exibição atual com base nos eventos de progresso ou no estado inicial
  const currentStatus = progress?.status || jobDetails?.status || 'Queued';
  const currentProgressPercent = progress?.progressPercent || 0;

  return (
    <div className="min-h-screen bg-gray-50 py-8 px-4 sm:px-6 lg:px-8">
      <div className="max-w-5xl mx-auto space-y-8">
        
        <header className="flex justify-between items-center bg-white p-6 rounded-lg shadow-sm border border-gray-200">
          <div className="flex items-center space-x-3">
            <div className="p-2 bg-blue-100 rounded-lg">
              <Database className="w-8 h-8 text-blue-600" />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-gray-900">Centro de Controle ETL</h1>
              <p className="text-sm text-gray-500">Processamento assíncrono com feedback em tempo real</p>
            </div>
          </div>
          <div className="flex items-center space-x-2">
            <span className="text-sm text-gray-500">SignalR:</span>
            <span className={`px-2 py-1 text-xs font-semibold rounded-full border ${
              connectionState === 'Connected' ? 'bg-green-100 text-green-800 border-green-200' :
              connectionState === 'Connecting' || connectionState === 'Reconnecting' ? 'bg-yellow-100 text-yellow-800 border-yellow-200' :
              'bg-red-100 text-red-800 border-red-200'
            }`}>
              {connectionState === 'Connected' ? 'Conectado' : 
               connectionState === 'Connecting' ? 'Conectando' :
               connectionState === 'Reconnecting' ? 'Reconectando' :
               'Desconectado'}
            </span>
          </div>
        </header>

        {error && (
          <div className="bg-red-50 border-l-4 border-red-400 p-4 rounded">
            <div className="flex">
              <div className="ml-3">
                <p className="text-sm text-red-700">{error}</p>
              </div>
            </div>
          </div>
        )}

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
          <div className="lg:col-span-1">
            <JobLauncher 
              onStart={startJob} 
              disabled={isLoading || (currentStatus !== 'Queued' && currentStatus !== 'Completed' && currentStatus !== 'Failed' && currentStatus !== 'PartiallyFailed')} 
            />
          </div>

          <div className="lg:col-span-2 space-y-6">
            {jobId && (
              <div className="bg-white p-6 rounded-lg shadow-sm border border-gray-200">
                <div className="flex justify-between items-center mb-6">
                  <div>
                    <h3 className="text-lg font-medium text-gray-900">Status do Job Atual</h3>
                    <p className="text-xs text-gray-500 font-mono mt-1">ID: {jobId}</p>
                  </div>
                  <StatusBadge status={currentStatus} />
                </div>

                <ProgressBar progressPercent={currentProgressPercent} status={currentStatus} />

                {progress && <BatchMetrics progress={progress} />}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

export default App;
