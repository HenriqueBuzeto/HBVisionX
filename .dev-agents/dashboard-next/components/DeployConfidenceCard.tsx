'use client';

import { useState, useEffect } from 'react';
import { Shield, AlertTriangle, CheckCircle, Activity } from 'lucide-react';

interface DeployConfidenceData {
  score: number;
  classification: 'excellent' | 'good' | 'caution' | 'risky' | 'blocked';
  factors: Array<{
    name: string;
    weight: number;
    score: number;
    impact: string;
    details: string;
  }>;
  calculatedAt: string;
}

/**
 * Deploy Confidence Card - FASE 10.1
 * 
 * Card compacto de deploy confidence para o layout adaptativo.
 */
export default function DeployConfidenceCard() {
  const [data, setData] = useState<DeployConfidenceData | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchConfidence();
    const interval = setInterval(fetchConfidence, 30000);
    return () => clearInterval(interval);
  }, []);

  const fetchConfidence = async () => {
    try {
      const response = await fetch('http://localhost:3011/api/overview');
      const result = await response.json();
      
      if (result.deployConfidence) {
        setData(result.deployConfidence);
      }
    } catch (error) {
      console.error('Erro ao buscar deploy confidence:', error);
    } finally {
      setIsLoading(false);
    }
  };

  const getScoreColor = (score: number) => {
    if (score >= 90) return 'text-green-400';
    if (score >= 75) return 'text-blue-400';
    if (score >= 60) return 'text-yellow-400';
    if (score >= 40) return 'text-orange-400';
    return 'text-red-400';
  };

  const getScoreBg = (score: number) => {
    if (score >= 90) return 'bg-green-500/10 border-green-500';
    if (score >= 75) return 'bg-blue-500/10 border-blue-500';
    if (score >= 60) return 'bg-yellow-500/10 border-yellow-500';
    if (score >= 40) return 'bg-orange-500/10 border-orange-500';
    return 'bg-red-500/10 border-red-500';
  };

  const getClassificationIcon = (classification: string) => {
    switch (classification) {
      case 'excellent':
        return <CheckCircle className="w-5 h-5 text-green-400" />;
      case 'good':
        return <CheckCircle className="w-5 h-5 text-blue-400" />;
      case 'caution':
        return <Activity className="w-5 h-5 text-yellow-400" />;
      case 'risky':
        return <AlertTriangle className="w-5 h-5 text-orange-400" />;
      case 'blocked':
        return <AlertTriangle className="w-5 h-5 text-red-400" />;
      default:
        return <Shield className="w-5 h-5 text-slate-400" />;
    }
  };

  const getClassificationLabel = (classification: string) => {
    switch (classification) {
      case 'excellent':
        return 'Excelente';
      case 'good':
        return 'Bom';
      case 'caution':
        return 'Cautela';
      case 'risky':
        return 'Arriscado';
      case 'blocked':
        return 'Bloqueado';
      default:
        return classification;
    }
  };

  if (isLoading) {
    return (
      <div className="bg-gradient-to-br from-slate-900 to-slate-800 rounded-xl border border-slate-700 p-6">
        <div className="flex items-center justify-center h-32">
          <Activity className="w-8 h-8 text-slate-400 animate-spin" />
        </div>
      </div>
    );
  }

  if (!data) {
    return (
      <div className="bg-gradient-to-br from-slate-900 to-slate-800 rounded-xl border border-slate-700 p-6">
        <div className="text-center text-slate-400">
          <Shield className="w-8 h-8 mx-auto mb-2 opacity-50" />
          <p>Dados não disponíveis</p>
        </div>
      </div>
    );
  }

  return (
    <div className={`bg-gradient-to-br from-slate-900 to-slate-800 rounded-xl border p-6 ${getScoreBg(data.score)}`}>
      <div className="flex items-center justify-between mb-4">
        <div className="flex items-center gap-2">
          <Shield className="w-5 h-5 text-slate-400" />
          <h3 className="text-lg font-semibold text-white">Deploy Confidence</h3>
        </div>
        {getClassificationIcon(data.classification)}
      </div>

      <div className="flex items-end gap-3 mb-4">
        <span className={`text-5xl font-bold ${getScoreColor(data.score)}`}>
          {data.score}
        </span>
        <span className="text-xl text-slate-400 mb-2">/100</span>
      </div>

      <div className={`inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-sm font-medium mb-4 ${
        data.score >= 75 ? 'bg-green-500/20 text-green-400' :
        data.score >= 60 ? 'bg-yellow-500/20 text-yellow-400' :
        'bg-red-500/20 text-red-400'
      }`}>
        {getClassificationLabel(data.classification)}
      </div>

      <div className="space-y-2">
        {data.factors.slice(0, 3).map((factor, idx) => (
          <div key={idx} className="flex items-center justify-between text-sm">
            <span className="text-slate-400">{factor.name}</span>
            <div className="flex items-center gap-2">
              <div className="w-24 h-2 bg-slate-700 rounded-full overflow-hidden">
                <div
                  className={`h-full transition-all ${
                    factor.score >= 75 ? 'bg-green-500' :
                    factor.score >= 50 ? 'bg-yellow-500' :
                    'bg-red-500'
                  }`}
                  style={{ width: `${factor.score}%` }}
                />
              </div>
              <span className="text-slate-300 w-8 text-right">{factor.score}</span>
            </div>
          </div>
        ))}
      </div>

      <div className="mt-4 pt-4 border-t border-slate-700">
        <p className="text-xs text-slate-500 text-right">
          Atualizado: {new Date(data.calculatedAt).toLocaleTimeString('pt-BR')}
        </p>
      </div>
    </div>
  );
}
