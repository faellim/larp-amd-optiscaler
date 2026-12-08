<h1 align="center"><img src="assets/horizonte-capa.jpg" alt="LARP Horizonte" width="100%"></h1>

<p align="center">Launcher comunitário em português para o LARP no Windows x64.<br>Escolha sua placa, ajuste o perfil gráfico e continue do seu último save.</p>

<p align="center">
  <a href="https://github.com/faellim/larp-amd-optiscaler/releases/download/v1.6.0-beta.2/LarpLauncher.exe"><img src="assets/baixar.svg" width="280" alt="Baixar a versão de teste para Windows x64 (.exe)"></a>
  <br>
  <a href="https://github.com/faellim/larp-amd-optiscaler/releases/tag/v1.6.0-beta.2">Notas do teste AMD 4.6</a>
</p>

## Primeira partida

1. **Baixe o launcher.** Guarde `LarpLauncher.exe` em uma pasta própria, com permissão de gravação, e abra o arquivo.
2. **Confira sua placa de vídeo.** Selecione a família da sua GPU e clique em **Instalar para Radeon** ou **Instalar para RTX**. O launcher baixa o pacote correspondente e confere o SHA-256. Se faltarem componentes essenciais, use **Reparar instalação**. O reparo baixa o pacote verificado e repõe os arquivos de runtime ausentes ou vazios. Saves, cache e ajustes existentes são preservados.
3. **Escolha a pasta do jogo.** Clique em **Escolher pasta do jogo** e selecione o diretório da sua cópia do jogo que contém `game_scarlett_master.exe`. Se o seu progresso está em outra instalação, use **Importar save…** antes de continuar.
4. **Clique em Jogar.** O perfil inicial usa **Series S**, modo **Qualidade** e geração de quadros **desligada**.

**Já usa o Horizonte?** Guarde o executável de teste ao lado do atual, com outro nome. O perfil Radeon instala a 4.6 em `install-amd-4.6\Larp` e compila seu próprio cache de shaders na primeira partida. Para continuar seu progresso, clique em **Importar save…** e selecione a pasta anterior `install\Larp`. Para voltar à versão anterior, abra o executável anterior.

![Tela do Horizonte com seleção de GPU, qualidade de imagem, geração de quadros e acesso aos saves](horizonte.png)

## Qual perfil usar?

| Sua placa | Reconstrução de imagem | Geração de quadros opcional |
| --- | --- | --- |
| AMD Radeon | FSR via OptiScaler ou FSR do LARP | FSR 2× ou XeSS 2× |
| GeForce RTX 20 ou 30 | DLSS ou FSR nativo do LARP | FSR 2× ou MVFG 2–6× |
| GeForce RTX 40 | DLSS ou FSR nativo do LARP | DLSS FG 2×, FSR 2× ou MVFG 2–6× |
| GeForce RTX 50 | DLSS ou FSR nativo do LARP | DLSS FG 2–4×, FSR 2× ou MVFG 2–6× |

Você pode escolher **Series S** ou **Series X** e usar os modos **Nativo**, **Qualidade**, **Equilibrado** ou **Desempenho**. A versão Radeon 4.6 oferece ainda **Ultra desempenho**. No perfil GeForce há também **Ultra qualidade**. Na Radeon, a primeira seleção de XeSS 2× inicia o download verificado do SDK Intel na próxima partida.

**Na Radeon 4.6, o F10 mostra FSR nos dois modos.** Ao clicar em **Jogar**, o Horizonte seleciona a entrada FSR do jogo. Com **FSR via OptiScaler**, pressione **Insert** durante a partida para conferir a reconstrução ativa. Com **FSR do LARP**, o jogo usa sua própria implementação. A seleção continua marcada quando você sai e abre o launcher de novo.

Os ajustes personalizados de qualidade e geração de quadros do menu F10 aparecem no launcher. Ao alternar entre placas, o Horizonte lembra as escolhas em edição durante a sessão.

Se o minimapa ou a barra de vida piscar, selecione **Geração de quadros → Desligada**. O reconstrutor de imagem continua ativo. Para recuperar os ajustes iniciais da placa selecionada, clique em **Restaurar perfil** e depois em **Jogar**.

| Atalho durante o jogo | Função |
| --- | --- |
| **F9** | Mostrar o desempenho |
| **F10** | Abrir os ajustes do LARP |
| **Insert** | Abrir o painel durante a partida com **FSR via OptiScaler** selecionado |

## Continuar de um save anterior

Com o jogo fechado, selecione o perfil de destino já instalado e clique em **Importar save…**. Escolha a pasta `Larp` da instalação antiga ou atual. O Horizonte também reconhece as pastas `data`, `7952987A` e `saves`. Se usava o diretório padrão do LARP, procure em `%LOCALAPPDATA%\larp\data`.

O launcher verifica a cópia antes de ativá-la. Aceita contêineres antigos e versões com manifesto e blobs. Uma pasta vazia ou um manifesto sem os dados correspondentes não substitui o progresso atual. Se o destino já contém progresso, o launcher pede confirmação e guarda a cópia anterior em `data\7952987A\backup-…\saves`. Para restaurá-la, importe a pasta `saves` desse backup.

**Onde meu jogo está salvando agora?** Na seção **Save desta instalação**, clique em **Abrir pasta** para ver os arquivos ou em **Copiar** para obter o caminho completo. Cada perfil tem sua própria pasta de instalação.

<details>
<summary><strong>Pacotes, pastas e migração de cache</strong></summary>

| Perfil | Componentes instalados | Pasta ao lado do launcher |
| --- | --- | --- |
| Radeon | [LARP AMD 4.6 de iceboerg00](https://github.com/iceboerg00/larp-amd/releases/tag/amd-4.6) e [OptiScaler v0.9.5](https://github.com/optiscaler/OptiScaler/releases/tag/v0.9.5) | `install-amd-4.6\Larp` |
| GeForce | [LARP v1.2.4 para NVIDIA](https://github.com/larpcity/larp/releases/tag/v1.2.4), com DLSS e FSR do pacote | `install-rtx\Larp` |

O Horizonte reconhece uma instalação direta desta build pelo arquivo `BUILD.txt`. Para comparar as versões Radeon, use pastas separadas e deixe a primeira execução gerar o cache da 4.6.

</details>

<details>
<summary><strong>Requisitos e compilação pelo código-fonte</strong></summary>

O launcher usa Windows x64 e .NET Framework 4.x. A instalação precisa de internet, Windows PowerShell, `curl.exe` e `tar.exe` com suporte a 7z para o pacote Radeon. Cada jogador fornece sua cópia do jogo.

Para gerar `LarpLauncher.exe`, execute na raiz do repositório:

```powershell
.\build.ps1
```

Para executar a suíte de regressão local, use `.\tests\run.ps1` com o jogo fechado. Para testar também os downloads e o reparo com os pacotes oficiais, use `.\tests\packages.ps1`.

Para assinar uma versão com seu certificado de **assinatura de código** no repositório pessoal do Windows, abra o terminal do Windows SDK com `signtool.exe` no PATH e execute `.\build.ps1 -SigningThumbprint <impressão-digital-do-certificado>`. A compilação verifica a assinatura Authenticode e o carimbo de tempo antes de substituir o executável de saída.

Para instalar pelo terminal, use `.\install.ps1 -Channel AMD` ou `.\install.ps1 -Channel RTX`.

</details>
