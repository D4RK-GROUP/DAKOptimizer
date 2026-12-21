# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; caveira 3D procedural local em WebView2 com rotação, partículas, scanner e cores de risco; inventário Appx/UWP com proteção de pacotes essenciais e remoção somente após confirmação explícita; e gerenciamento de serviços com snapshot/restauração e lista de proteção. O lote foi coberto por testes com backends falsos e não altera o Windows durante os testes.

Este lote também implementa Network Optimizer (adaptadores, DNS, ping/latência e flush/troca de DNS com confirmação), Storage Cleaner (inventário limitado a diretórios temporários aprovados e exclusão somente após confirmação), e App Installer (winget com validação de ID, preview e confirmação). Operações de DNS e limpeza confirmadas podem ser registradas no ChangeJournal quando o chamador fornece um journal.

## Matriz de conclusão

- **Caveira 3D:** implementada e compilada no Actions; a validação visual em hardware Windows ainda é necessária.
- **Catálogo de 80 ajustes:** pendente; o catálogo atual contém apenas ajustes com diagnóstico ou executor concreto.
- **Debloat completo:** parcial; inventário Appx e bloqueio de pacotes essenciais existem, mas a remoção em lote, restauração e UI completa ainda não.
- **Gerenciamento completo de serviços:** parcial; inventário, proteção, snapshot e restauração suportada existem, mas faltam UI completa, start type e cobertura integral.
- **Telemetria:** pendente.
- **Gaming Boost:** pendente.
- **Restauração individual de cada ajuste:** parcial; transparência possui restauração real e o journal/backup são a base para os demais, mas nem todo ajuste tem restore.

O projeto ainda não deve ser tratado como v1.0.0. O instalador não oferece rollback de pacotes e a limpeza não tenta recuperar arquivos excluídos.

## Build

No Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O GitHub Actions restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.

O inventário de tarefas agendadas e os detalhes ampliados do Windows foram adicionados ao diagnóstico. Eles são somente leitura até que exista uma política de alteração e restauração verificável.
