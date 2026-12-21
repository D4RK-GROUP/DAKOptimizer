# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; e uma caveira procedural local em WebView2 com rotação, partículas, scanner e estados de risco. Os testes usam backends falsos quando uma operação poderia alterar o Windows.

A interface principal agora possui navegação funcional para Dashboard, PC Smart Optimizer, DAK Game Optimizer, Biblioteca, Catálogo e Histórico. O PC Smart consolida hardware, performance, processos e armazenamento em recomendações individualizadas. O Game Optimizer detecta processos/Steam, mantém perfis JSON, suporta prioridade Normal/AboveNormal/High em sessão confirmada, registra o estado anterior e fornece `LaunchAndOptimize`/`MonitorAndRestoreAsync` para restauração ao encerrar.

O PC Smart também possui uma ação de **otimização segura** que usa os executores mapeados, sempre com confirmação, backup e histórico. Recomendações de pressão de CPU/RAM oferecem acesso ao Gerenciador de Tarefas em vez de fingir uma otimização automática. A biblioteca de jogos extrai o ícone nativo do executável quando o caminho está disponível. Para análise textual opcional por Gemini, configure `GEMINI_API_KEY` no ambiente do Windows; o modelo e endpoint podem ser alterados com `DAK_GEMINI_MODEL` e `DAK_GEMINI_ENDPOINT`. A IA só analisa e explica: não aplica ajustes.

O catálogo contém **101 entradas distintas e auditáveis**, agrupadas por performance, privacidade, rede, armazenamento, serviços, inicialização, gaming, diagnóstico e segurança. Cada item é classificado como somente leitura, executor disponível, parcial ou planejado. A interface oferece ação real para **11 preferências HKCU** de performance, gaming e privacidade, com confirmação, backup, verificação pós-escrita e restauração condicionada; também oferece limpeza real do cache DNS, explicitamente marcada como não restaurável. Os demais itens continuam honestamente classificados como diagnóstico, parcial ou planejado.

## Matriz de conclusão

- **Caveira 3D:** procedural 3D em canvas/WebView2, com animação e estados de risco; ainda não é um modelo WebGL/Three.js importado.
- **Catálogo de 80 ajustes:** catálogo expandido para 101 entradas distintas; 11 preferências HKCU possuem executor real nesta beta, além do flush DNS, e os demais itens permanecem classificados sem promessa falsa.
- **PC Smart Optimizer:** integrado à interface e validado em build/testes; recomendações são baseadas em hardware e medições reais.
- **Game Optimizer:** integrado à interface; permite selecionar jogos detectados, adicionar executáveis manualmente, salvar/editar perfis, escolher prioridade, iniciar com confirmação, monitorar a sessão e restaurar pelo encerramento ou pelo histórico.
- **Debloat:** parcial; inventário Appx e proteção de pacotes essenciais existem, mas remoção em lote e restauração completa ainda não são declaradas.
- **Gerenciamento de serviços:** parcial; inventário, proteção e snapshots existem, mas a UI e a cobertura integral de operações ainda não estão concluídas.
- **Telemetria e privacidade:** diagnóstico com detecção de suporte e risco; alterações opt-in e cobertura ampla ainda estão em evolução.
- **Restauração individual:** real para módulos que registram handler e backup; não é universal para todas as entradas do catálogo.
- **Upscaling/Frame Generation:** infraestrutura e documentação de limitação; não são apresentados como implementados sem pipeline gráfico validado em hardware real.

## Evidências recentes

- Commit anterior validado: `946bd50`.
- Actions anterior aprovado: [50883765050](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50883765050).
- Esta etapa conecta executores reais ao catálogo; o link do Actions será atualizado após a validação do novo commit.
- Build: no Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O workflow restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.

A Release beta correspondente ao ZIP validado está em [beta-30b02b9](https://github.com/D4RK-GROUP/DAKOptimizer/releases/tag/beta-30b02b9); ela não deve ser confundida com uma Release final `v1.0.0`.
