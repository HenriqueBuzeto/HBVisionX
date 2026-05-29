'use client';

import Topbar from '@/components/Topbar';
import KPICards from '@/components/KPICards';
import RiskHeatmap from '@/components/RiskHeatmap';
import IncidentTimeline from '@/components/IncidentTimeline';
import IncidentInbox from '@/components/IncidentInbox';
import AICTOSummary from '@/components/AICTOSummary';
import QualityGatePanel from '@/components/QualityGatePanel';
import GitDeployPanel from '@/components/GitDeployPanel';
import OperationalStream from '@/components/OperationalStream';
import CommandPalette from '@/components/CommandPalette';
import LiveOperationalStream from '@/components/LiveOperationalStream';
import VisualEngineeringTimeline from '@/components/VisualEngineeringTimeline';

export default function Dashboard() {
  return (
    <div className="min-h-screen bg-background text-foreground pb-12">
      <Topbar />
      <CommandPalette />
      
      <div className="container mx-auto px-6 py-8 space-y-6">
        {/* Cartões de KPI Principais */}
        <KPICards />

        {/* Layout Principal: Painel Lateral de Controle + Área de Operações */}
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          
          {/* Coluna Esquerda: Controle de Qualidade, Deploy e Incidentes */}
          <div className="lg:col-span-1 space-y-6">
            <GitDeployPanel />
            <QualityGatePanel />
            <IncidentInbox />
            <IncidentTimeline />
          </div>

          {/* Coluna Direita: Inteligência de Engenharia, Heatmap e Streams em Tempo Real */}
          <div className="lg:col-span-2 space-y-6">
            <AICTOSummary />
            <RiskHeatmap />
            <LiveOperationalStream />
            <VisualEngineeringTimeline />
            <OperationalStream />
          </div>
          
        </div>
      </div>
    </div>
  );
}



