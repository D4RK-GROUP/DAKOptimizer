# DAK Optimizer — Status oficial do projeto

Este arquivo é a referência oficial do estado do projeto. Toda funcionalidade considerada implementada deve existir no código deste repositório, possuir testes compatíveis e ser validada pelo GitHub Actions.

## Ainda não concluído

- [ ] Release `DAK Optimizer v1.0.0` publicada
- [ ] Caveira 3D animada com rotação, partículas, scanner, glitch e estados SAFE/CAUTION/DANGER
- [ ] Catálogo completo com pelo menos 80 otimizações reais, documentadas e testáveis
- [ ] Debloat funcional com desinstalação individual, em lote e restauração quando confiável
- [ ] Gerenciamento completo e seguro de serviços do Windows
- [ ] Sistema completo de backup, histórico e restauração individual, por categoria e geral

## Base já validada

- [x] Repositório público e workflow do GitHub Actions
- [x] Build Windows x64 self-contained
- [x] Diagnóstico WMI inicial de Windows e hardware
- [x] Histórico persistente de operações
- [x] Armazenamento inicial de backups JSON
- [x] Testes automatizados de persistência
- [x] Diagnóstico de privacidade/telemetria com detecção de suporte e risco; alterações opt-in
- [x] Gaming Boost limitado a coleta de processos/energia/CPU/RAM/GPU e perfil temporário restaurável
- [x] Detecção somente leitura de BlueStacks, LDPlayer e MEmu
- [x] Coordenador de restauração individual para módulos que registram handler e backup

## Incremento implementado neste lote

- Appx/UWP: inventário, identificação documentada de pacotes essenciais e remoção protegida por confirmação explícita via API; não é debloat completo.
- Serviços: captura de estado, alteração/restauração quando possível e proteção para Defender, Firewall, Windows Update, rede e RPC; não é gerenciamento completo.
- Testes isolados usam runners/backends falsos e não alteram o Windows real.
- Privacidade, Gaming Boost e emuladores usam backends/fonte de processos injetáveis nos testes; Defender, Firewall, Windows Update, TPM e Secure Boot não são alterados.

## Regra de atualização

Cada alteração deve ser commitada e enviada para `main`. A Release `v1.0.0` só poderá ser criada quando todos os itens obrigatórios estiverem implementados, testados em runner Windows e documentados. Nenhum botão ou módulo deve ser apresentado como funcional se ainda for apenas uma demonstração.
