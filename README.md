# LARP AMD com OptiScaler

Instalador comunitário para Windows x64 com **LARP v1.2.3-amd.2** e **OptiScaler v0.9.5**. O perfil vem com saída padrão de 1080p no Series S, FSR no modo Quality e geração de quadros desligada. Foi usado numa Radeon RX 7600. O desempenho varia conforme o PC e a cena.

## Instalação

1. Baixe o ZIP deste repositório em **Code → Download ZIP** e extraia o conteúdo.
2. Abra **install.cmd**. O instalador baixa cerca de 200 MB das releases oficiais e verifica o SHA-256 dos dois arquivos.
3. Na pasta **install\Larp**, execute **configure.cmd** e indique a pasta que contém o executável da sua própria cópia do jogo.
4. Abra **series-s.cmd**. O primeiro início pode demorar enquanto o LARP prepara o cache de shaders.

O jogo deve indicar **FSR 4.1.2** na parte superior do painel do OptiScaler, aberto com **Insert**, se o driver e a GPU suportarem essa versão. **F9** mostra o desempenho. O Frame Generation fica desligado porque causou cintilação no HUD durante o teste.

O instalador precisa de PowerShell, curl e um `tar.exe` que extraia arquivos 7z. Ele cria uma pasta nova para que a instalação do teste fique independente.

## Créditos

Os programas e suas licenças vêm das releases de [LarpCity](https://github.com/larpcity/larp/releases/tag/v1.2.3-amd.2) e [OptiScaler](https://github.com/optiscaler/OptiScaler/releases/tag/v0.9.5). Este repositório contém apenas o instalador e o perfil de configuração.
