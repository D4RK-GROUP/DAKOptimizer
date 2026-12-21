# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; interface inicial em modo somente leitura; testes de persistência; inventário Appx/UWP com proteção de pacotes essenciais e remoção somente após confirmação explícita; e gerenciamento de serviços com snapshot/restauração e lista de proteção. O lote foi coberto por testes com backends falsos e não altera o Windows durante os testes.

Este lote também implementa Network Optimizer (adaptadores, DNS, ping/latência e flush/troca de DNS com confirmação), Storage Cleaner (inventário limitado a diretórios temporários aprovados e exclusão somente após confirmação), e App Installer (winget com validação de ID, preview e confirmação). Operações de DNS e limpeza confirmadas podem ser registradas no ChangeJournal quando o chamador fornece um journal.

Ainda não estão implementados: catálogo de 80 ajustes, caveira 3D, debloat completo, gerenciamento completo de serviços, telemetria, Gaming Boost, restauração de cada ajuste e demais módulos avançados. O lote Appx/serviços continua incremental e não deve ser tratado como debloat ou gerenciamento completo. O instalador não oferece rollback de pacotes e a limpeza não tenta recuperar arquivos excluídos.

## Build

No Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O GitHub Actions restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.
