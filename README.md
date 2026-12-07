# LARP AMD com OptiScaler

Launcher comunitário para Windows x64. Instala o **LARP v1.2.3-amd.2** e o **OptiScaler v0.9.5** e inicia o perfil Series S. O perfil inicial usa FSR Quality, AMD Anti-Lag 2 e geração de quadros desligada. Foi testado numa Radeon RX 7600.

## Como jogar

1. [Baixe o LarpLauncher.exe](https://github.com/faellim/larp-amd-optiscaler/releases/latest/download/LarpLauncher.exe) e coloque-o numa pasta própria em que você possa gravar arquivos.
2. Abra o launcher e clique em **Instalar LARP + OptiScaler**. Ele baixa cerca de 200 MB dos projetos oficiais e confere o SHA-256 dos dois pacotes.
3. Clique em **Procurar**, selecione a pasta da sua cópia do jogo que contém `game_scarlett_master.exe` e clique em **Jogar**. O primeiro início prepara o cache de shaders.

O launcher guarda a instalação em `install\Larp` ao lado do executável e lembra a pasta do jogo após a primeira partida. Se usou o instalador v1.0.0, coloque o launcher ao lado da pasta `install`. Para usar uma instalação existente que já tenha o OptiScaler como `bin\dxgi.dll`, coloque o launcher dentro da pasta `Larp`.

Durante o jogo, **Insert** abre o OptiScaler, **F9** mostra o desempenho e **F10** abre os ajustes do LARP.

## Requisitos e código

Windows x64 com .NET Framework 4.x, Windows PowerShell, curl e tar com suporte a 7z. A instalação inicial precisa de internet. O código do launcher está em `Launcher.cs`. Execute `build.ps1` para gerar o executável ou `install.cmd` para usar o instalador de terminal.

Os componentes e suas licenças vêm das releases de [LarpCity](https://github.com/larpcity/larp/releases/tag/v1.2.3-amd.2) e [OptiScaler](https://github.com/optiscaler/OptiScaler/releases/tag/v0.9.5). Cada jogador fornece os próprios arquivos do jogo.
