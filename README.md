# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; e uma caveira procedural local em WebView2 com rotação, partículas, scanner e estados de risco. Os testes usam backends falsos quando uma operação poderia alterar o Windows.

A interface principal agora possui navegação funcional para Dashboard, PC Smart Optimizer, DAK Game Optimizer, Biblioteca, Catálogo e Histórico. O PC Smart consolida hardware, performance, processos e armazenamento em recomendações individualizadas. O Game Optimizer detecta processos/Steam, mantém perfis JSON, suporta prioridade Normal/AboveNormal/High em sessão confirmada, registra o estado anterior e fornece `LaunchAndOptimize`/`MonitorAndRestoreAsync` para restauração ao encerrar.

O catálogo contém **101 entradas distintas e auditáveis**, agrupadas por performance, privacidade, rede, armazenamento, serviços, inicialização, gaming, diagnóstico e segurança. O catálogo não mascara limitações: cada item informa se é diagnóstico, infraestrutura ou possui executor conectado. A transparência do Windows, rede, limpeza aprovada, WinGet, Gaming Boost limitado e restauração registrada permanecem protegidos por confirmação e backup quando aplicável.

## Matriz de conclusão

- **Caveira 3D:** procedural 3D em canvas/WebView2, com animação e estados de risco; ainda não é um modelo WebGL/Three.js importado.
- **Catálogo de 80 ajustes:** catálogo expandido para 101 entradas distintas, com teste de quantidade e unicidade; nem todos os 101 itens possuem executor de alteração.
- **PC Smart Optimizer:** integrado à interface e validado em build/testes; recomendações são baseadas em hardware e medições reais.
- **Game Optimizer:** integrado à interface; detecção Steam/processos, perfis, inicialização confirmada, prioridade segura e restauração monitorada foram adicionados.
- **Debloat:** parcial; inventário Appx e proteção de pacotes essenciais existem, mas remoção em lote e restauração completa ainda não são declaradas.
- **Gerenciamento de serviços:** parcial; inventário, proteção e snapshots existem, mas a UI e a cobertura integral de operações ainda não estão concluídas.
- **Telemetria e privacidade:** diagnóstico com detecção de suporte e risco; alterações opt-in e cobertura ampla ainda estão em evolução.
- **Restauração individual:** real para módulos que registram handler e backup; não é universal para todas as entradas do catálogo.
- **Upscaling/Frame Generation:** infraestrutura e documentação de limitação; não são apresentados como implementados sem pipeline gráfico validado em hardware real.

## Evidências recentes

- Commit da integração: `aab0cbf`.
- Actions aprovado para interface e sessões: [50866629945](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50866629945).
- Commit do catálogo: `b0e42e7`.
- Actions aprovado para catálogo, testes e ZIP: [50866964085](https://github.com/D4RK-GROUP/DAKOptimizer/actions/runs/50866964085).
- Build: no Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O workflow restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.

A Release de build validada `build-0051cf8` não deve ser confundida com uma Release final `v1.0.0`.
