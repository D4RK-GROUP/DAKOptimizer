# DAK Optimizer — Relatório de implementação

A versão atual é uma build beta validada e ainda não é a Release final `v1.0.0`.

| Recurso | Estado real | Código/evidência |
|---|---|---|
| Caveira animada | Parcial concluído | `src/DAKOptimizer.App/assets/skull/skull.html`; cena procedural local em canvas/WebView2 com rotação, partículas, scanner e estados de risco. Ainda não é modelo WebGL/Three.js importado. |
| PC Smart Optimizer | Integrado | `PcSmartOptimizer.cs` e `MainWindow.xaml.cs`; coleta hardware, performance, processos e armazenamento, produz recomendações contextualizadas. |
| Game Optimizer | Integrado | `GameOptimizer.cs` e `MainWindow.xaml.cs`; seleção Steam/processos, executável manual, perfis JSON editáveis, prioridade segura, inicialização confirmada e monitoramento com restauração. |
| Navegação da interface | Concluído para a beta | `MainWindow.xaml`; abas e botões laterais abrem Dashboard, PC Smart, Game, Biblioteca, Catálogo e Histórico. |
| Catálogo 80+ | Catálogo concluído; execução parcial ampliada | `TweakCatalog.cs` contém 101 IDs únicos e descritos. O `WindowsTweakExecutor` agora mapeia 11 preferências HKCU reais de performance, gaming e privacidade, com confirmação, backup, verificação pós-escrita e restauração condicionada; somente itens com executor conectado são marcados como aplicáveis. |
| Debloat | Parcial | Inventário Appx, identificação de pacotes essenciais e remoção protegida existem; remoção em lote e restauração completa ainda não são declaradas. |
| Serviços | Parcial | Inventário, proteção e snapshots existem; UI e cobertura integral das operações ainda estão em evolução. |
| Backup | Parcial/concreto | `BackupStore` grava e lê JSON; `ChangeJournal` persiste histórico. A cobertura depende do módulo que registra o backup. |
| Restauração | Parcial/concreta | Histórico mostra detalhes e restaurabilidade; a interface confirma e restaura individualmente os 11 ajustes HKCU mapeados e sessões Game quando o estado atual ainda corresponde ao valor aplicado. Não existe restauração universal do catálogo. |
| Diagnóstico | Concluído na base beta | WMI, CPU, RAM, GPUs, discos, TPM, Secure Boot, processos, serviços, inicialização, tarefas e armazenamento existentes. |
| Upscaling/Frame Generation | Não declarado concluído | Não há simulação de FPS; a infraestrutura e as limitações ficam documentadas até existir pipeline gráfico legal e validado. |
| Testes | Validado anteriormente; nova validação pendente | Smart/Game, perfis, restauração, diagnósticos e catálogo; Actions [50883765050](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50883765050) aprovou restore, `dotnet test`, publish e ZIP. A nova ligação do catálogo será validada no próximo workflow. |
| ZIP Windows x64 | Concluído como build beta | Gerado pelo workflow self-contained; ainda não representa `v1.0.0`. |

## Commits e evidências

A versão anterior validada é o commit `946bd50`, com Actions em [50883765050](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50883765050) e Release [beta-946bd50](https://github.com/D4RK-GROUP/DAKOptimizer/releases/tag/beta-946bd50). Esta etapa adiciona a ponte entre catálogo e executores Windows reais.

## Critério para a Release 1.0.0

Uma Release final só será criada quando os módulos ainda parciais tiverem implementação real, testes automatizados ou controlados em Windows, tratamento de privilégios, documentação de risco e restauração verificável quando anunciada como reversível. Nenhum item deve ser considerado concluído apenas por ter uma tela, botão, classe ou entrada de catálogo.
