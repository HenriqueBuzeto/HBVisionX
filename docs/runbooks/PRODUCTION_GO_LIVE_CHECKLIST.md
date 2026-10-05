# Checklist de Entrada em Produção (Production Go-Live Checklist)

Este documento dita os requisitos mínimos obrigatórios para liberar o ambiente do ÓticaSaaS para GA ou piloto controlado.

---

## 1. Infraestrutura & DevOps
- [ ] Backup automático habilitado (RPO 15 min).
- [ ] Restore drill realizado e validado com sucesso (RTO < 30 min).
- [ ] Certificados SSL ativos.
- [ ] Monitoramento de logs estruturados ativo no Prometheus/Grafana.

## 2. Segurança & Conformidade (LGPD)
- [ ] Secrets rotacionados.
- [ ] Rate limits ativos por IP em endpoints sensíveis (auth, reset).
- [ ] PII identificadas e mascaramento configurado nos logs.

## 3. Operação & Negócio
- [ ] Tenant piloto criado e isolado no banco de dados.
- [ ] SLA comercial estabelecido e assinado.
- [ ] Playbook de incidentes publicado.
