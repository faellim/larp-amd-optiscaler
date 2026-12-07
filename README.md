# LARP Horizonte

Launcher comunitário em português para jogar com LARP no Windows x64. Escolha sua placa, o perfil de imagem e a pasta do jogo. A geração de quadros começa desligada.

[Baixar o launcher para Windows](https://github.com/faellim/larp-amd-optiscaler/releases/latest/download/LarpLauncher.exe)

![Janela do Horizonte com os ajustes gráficos, a pasta do jogo e os controles de save](horizonte.png)

## Primeira partida

1. Guarde o executável em uma pasta própria onde você possa gravar arquivos. Se já usava uma versão anterior deste launcher, feche a versão antiga e substitua o executável na mesma pasta.
2. Confira a família em **Placa de vídeo**. O launcher tenta identificar a GeForce instalada e permite ajustar a seleção manualmente. Clique em **Instalar para Radeon** ou **Instalar para RTX**. O instalador baixa os arquivos oficiais e verifica seus hashes SHA-256.
3. Clique em **Escolher pasta** e indique o diretório da sua cópia do jogo que contém `game_scarlett_master.exe`. Se já jogava em outra instalação, use **Importar save…** antes de iniciar.
4. Escolha os ajustes e clique em **Jogar**. **F10** abre o menu do LARP, **F9** mostra o desempenho e **Insert** abre o OptiScaler no perfil Radeon.

## Perfis gráficos

| Família selecionada | Reconstrução | Geração de quadros disponível no launcher |
| --- | --- | --- |
| AMD Radeon | FSR via OptiScaler 0.9.5 | Desligada, FSR 2× ou MVFG 2–6× |
| GeForce RTX 20 / 30 | DLSS ou FSR do LARP | Desligada, FSR 2× ou MVFG 2–6× |
| GeForce RTX 40 | DLSS ou FSR do LARP | As opções anteriores e DLSS FG 2× |
| GeForce RTX 50 | DLSS ou FSR do LARP | As opções anteriores e DLSS FG 2–4× |

**Restaurar perfil** seleciona Qualidade, Series S, o reconstrutor padrão da placa e geração de quadros desligada. Clique em **Jogar** para aplicar.

Os dois perfis oferecem Series S e Series X, com qualidade de imagem nativa, ultra qualidade, qualidade, equilibrada ou desempenho. As opções de geração dependem da família selecionada e do suporte do driver. Se o HUD piscar, selecione **Geração de quadros → Desligada**. Você ainda pode usar o upscaling.

O perfil Radeon usa o [LARP v1.2.3-amd.2](https://github.com/larpcity/larp/releases/tag/v1.2.3-amd.2) e o [OptiScaler v0.9.5](https://github.com/optiscaler/OptiScaler/releases/tag/v0.9.5). O perfil GeForce usa o [LARP v1.2.4 para NVIDIA](https://github.com/larpcity/larp/releases/tag/v1.2.4) com as bibliotecas nativas do pacote. Cada instalação tem seus próprios saves e ajustes em `install\Larp` (Radeon) ou `install-rtx\Larp` (GeForce). Se o launcher já estava dentro de uma pasta LARP compatível, pode continuar ali.

## Trazer um save

Com o jogo fechado e o perfil de destino instalado, clique em **Importar save…**. Selecione a pasta `Larp` da versão anterior ou atual. Também pode selecionar `data`, `7952987A` ou a própria `saves`. Para uma instalação que usava o caminho padrão do LARP fora do pacote portátil, procure em `%LOCALAPPDATA%\larp\data`.

O launcher copia os perfis e slots de `data\7952987A\saves` e conserva a origem. Se já houver saves no destino, ele pede confirmação e guarda a pasta anterior em `data\7952987A\backup-…\saves`. Para voltar a esse progresso, importe a pasta `saves` do backup. Em **Save desta instalação**, use **Abrir pasta** para acessar o destino ativo ou **Copiar** para obter o caminho completo. A transferência é pontual. Para migrar também o cache e as configurações de uma instalação, consulte o utilitário `update-from-old-folder.cmd` descrito nas [notas do LARP](https://github.com/larpcity/larp/releases/tag/v1.2.4).

## Compilar

Em Windows x64 com .NET Framework 4.x, execute `build.ps1` para gerar `LarpLauncher.exe`. A instalação usa Windows PowerShell, curl e tar (com suporte a 7z para Radeon). Para instalar pelo terminal, use `.\install.ps1 -Channel AMD` ou `.\install.ps1 -Channel RTX`. Cada jogador fornece os próprios arquivos do jogo.
