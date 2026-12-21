# DAK Optimizer — Status oficial do projeto

Este arquivo é a referência oficial do estado do projeto. Uma funcionalidade só é marcada como implementada quando existe no código, possui testes compatíveis e passa pelo GitHub Actions.

## Base validada

- [x] Repositório público e workflow do GitHub Actions.
- [x] Build Windows x64 self-contained.
- [x] Diagnóstico WMI de Windows e hardware.
- [x] Histórico persistente e armazenamento inicial de backups JSON.
- [x] Diagnóstico de privacidade/telemetria com detecção de suporte e risco.
- [x] Gaming Boost limitado a coleta e perfil temporário restaurável.
- [x] Detecção somente leitura de BlueStacks, LDPlayer e MEmu.
- [x] Coordenador de restauração individual para módulos que registram handler e backup.

## Incrementos validados mais recentes

- [x] Navegação WPF funcional para Dashboard, PC Smart, Game Optimizer, Biblioteca, Catálogo e Histórico.
- [x] PC Smart integrado à coleta de hardware, performance, processos e armazenamento, gerando recomendações com risco, impacto e evidência.
- [x] Game Optimizer integrado à detecção Steam/processos, seleção manual de executáveis, perfis JSON editáveis, prioridade Normal/AboveNormal/High, inicialização confirmada e monitoramento de encerramento.
- [x] Histórico com detalhes, identificação de restaurabilidade, confirmação e restauração individual para módulos que possuem handler real.
- [x] Catálogo com 101 entradas distintas, agrupadas por performance, privacidade, rede, armazenamento, serviços, inicialização, gaming, diagnóstico e segurança.
- [x] Teste automatizado de quantidade, unicidade e descrição do catálogo.
- [x] Executor Windows mapeado para 11 preferências HKCU de performance, gaming e privacidade, com confirmação, backup, verificação pós-escrita e restauração condicionada.
- [x] Ação real de limpeza do cache DNS conectada à UI, sem falsa promessa de restauração.
- [x] Actions aprovado anteriormente no commit `946bd50`: restore, testes, publish e ZIP em [50883765050](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50883765050).

## Ainda parcial ou não concluído

- [ ] Release final `DAK Optimizer v1.0.0`.
- [ ] Caveira como modelo WebGL/Three.js completo; a versão atual é uma cena procedural animada em canvas/WebView2.
- [ ] Executor de alteração para todos os 101 itens; 11 preferências HKCU já possuem executor real e o catálogo diferencia explicitamente diagnóstico de ação aplicável.
- [ ] Debloat completo com remoção em lote e restauração confiável.
- [ ] Gerenciamento completo de serviços com cobertura integral e UI de operações.
- [ ] Backup, histórico e restauração geral para todos os tipos de alteração.
- [ ] Métricas nativas de FPS/frametime quando não houver fonte confiável.
- [ ] Upscaling e Frame Generation reais validados em hardware; não há simulação de FPS.

## Regra de atualização

Cada alteração deve ser commitada e enviada para `main`. A Release `v1.0.0` só poderá ser criada quando os itens obrigatórios tiverem implementação real, testes no runner Windows, documentação de risco e restauração verificável quando anunciada como reversível. Nenhum botão, módulo ou entrada de catálogo deve ser apresentado como executor se ainda for somente diagnóstico.
