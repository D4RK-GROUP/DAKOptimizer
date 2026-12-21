# DAK Optimizer
Base modular WPF para diagnóstico responsável do Windows 11 x64. A base atual coleta informações em modo somente leitura e apresenta um catálogo inicial documentado; não aplica alterações sensíveis automaticamente.

## Build
Requer Windows 11 x64 e .NET SDK 10.x. Execute `BUILD_DAK.bat`. O executável self-contained sai em `artifacts/publish/win-x64`. O workflow do GitHub Actions restaura, testa, publica e gera `DAK-Optimizer-win-x64.zip`.

A especificação original inclui dezenas de módulos administrativos. Eles não são declarados como concluídos nesta base sem implementação, testes, backup e restauração verificável.
