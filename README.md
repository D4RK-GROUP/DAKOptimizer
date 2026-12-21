# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; interface inicial em modo somente leitura; testes de persistência; inventário Appx/UWP com proteção de pacotes essenciais e remoção somente após confirmação explícita; e gerenciamento de serviços com snapshot/restauração e lista de proteção. O lote foi coberto por testes com backends falsos e não altera o Windows durante os testes.

Ainda não estão implementados: catálogo de 80 ajustes, caveira 3D, debloat completo, gerenciamento completo de serviços, telemetria, Gaming Boost, restauração de cada ajuste, instalador e demais módulos avançados. O lote Appx/serviços é incremental e não deve ser tratado como debloat ou gerenciamento completo.

## Build

No Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O GitHub Actions restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.
