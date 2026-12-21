# DAK Optimizer

Projeto WPF modular para diagnóstico e administração responsável do Windows 11 x64. O repositório está em desenvolvimento incremental; a versão atual **não é v1.0.0**.

## Estado atual

A fundação implementa coleta real via WMI de sistema operacional, build, fabricante/modelo, CPU, núcleos/threads, RAM, GPUs e discos; histórico persistente de operações; armazenamento JSON de backups; interface inicial em modo somente leitura; testes de persistência; e GitHub Actions para publicar um build self-contained `win-x64`.

Ainda não estão implementados: catálogo de 80 ajustes, caveira 3D, debloat, serviços, telemetria, Gaming Boost, restauração de cada ajuste, instalador e demais módulos avançados. Eles não devem ser tratados como funcionais até terem implementação e testes no Windows.

## Build

No Windows 11 com .NET SDK 10.x, execute `BUILD_DAK.bat`. O GitHub Actions restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.
