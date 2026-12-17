# BackupSave

O BackupSave cria um **backup em ZIP ao carregar uma partida** de **My Summer Car (MSC)** ou **My Winter Car (MWC)**. No menu principal, abra **BACKUPS** para voltar a uma cópia anterior, guardar um ponto de restauração ou importar saves.

Em partidas no modo mortal, o mod também pode recuperar o save após a morte. **A recuperação usa a cópia feita ao entrar na partida.** O progresso posterior a essa cópia pode ser perdido.

## Instalação

1. Instale o MSCLoader no jogo em que vai usar o mod.
2. Com o jogo fechado, copie [BackupSave.dll](MOD/BackupSave.dll) para a pasta `Mods` usada pelo MSCLoader. Para usar nos dois jogos, instale a DLL em cada um.
3. Inicie o jogo e clique em **BACKUPS** no menu principal. Se o menu do MSCLoader estiver aberto, feche-o primeiro.

O botão usa os sons do próprio jogo ao passar o mouse e ao clicar. Ele fica acima de **CONTINUAR** quando essa opção está disponível e acima de **NOVO JOGO** nos demais casos.

## Como guardar e restaurar uma partida

| Item na lista | Quando é criado | Quanto tempo fica guardado |
| --- | --- | --- |
| **Backup automático** em verde | Ao carregar um save válido | Até ser excluído ou removido pelo limite de backups |
| **Ponto de restauração** em laranja, com prefixo `PR:` ou `RP:` | Ao clicar em **CRIAR PONTO** ou importar um backup externo | Até você excluí-lo |

**Para guardar o save atual**, abra **BACKUPS**, digite um nome opcional, como `Antes do rally`, e clique em **CRIAR PONTO**. O mod copia os arquivos que já estão salvos no disco. A data e a hora entram no nome automaticamente.

**Para voltar a uma cópia anterior**, selecione o item e clique em **RESTAURAR**. Confira o nome da cópia aplicada na faixa de avisos do painel. Feche o gerenciador e escolha **CONTINUAR** quando o jogo disponibilizar essa opção.

> **Restaurar substitui os dados da partida atual.** A restauração manual não cria uma cópia de segurança antes da troca. Se quiser poder desfazê-la, crie um ponto primeiro.

### Outras ações do painel

- **DELETAR** exclui a cópia selecionada. **ABRIR SAVE** abre a pasta da partida e **ABRIR BACKUP** abre a pasta de cópias do jogo atual.
- **DELETAR MESHSAVE.TXT** remove o arquivo de deformações do veículo. A opção automática faz isso sempre que o menu principal é carregado.
- **REINICIAR MENU** recarrega a cena manualmente. O mod já atualiza os botões ao restaurar ou importar um save.
- **FECHAR** ou **Esc** fecha o gerenciador. Se a tela de informações estiver aberta, **Esc** fecha essa tela primeiro.

A faixa do painel confirma as ações sem exigir um clique em OK. Confirmações e informações aparecem por 4 segundos. Avisos e erros ficam por 7 segundos.

## Restauração após a morte

Em **BACKUPS → Configurações de save**, escolha o **Modo de Restauração Automática**. Cada jogo guarda suas próprias preferências.

| Modo | O que acontece após a morte em uma partida mortal |
| --- | --- |
| **Desligada** | O mod não monitora a morte. Os backups ao carregar e a restauração manual continuam disponíveis. |
| **Restaurar Tudo** (padrão) | Recupera a cópia da entrada na partida, inclusive o estado das lápides naquela ocasião. |
| **Restaurar mantendo as lápides** | Recupera a mesma cópia e mantém o `graveyard.txt` atual da raiz do save. |

O mod lê `PlayerPermaDeath` ao validar o save. O monitor só é criado quando o jogo está no **modo mortal**, a restauração está ligada e o backup da partida foi concluído. Em saves imortais ou de mortalidade desconhecida, o monitor fica desligado sem alterar sua preferência.

Quando ativo, o monitor verifica a existência do arquivo principal uma vez por segundo. Se o arquivo desaparecer, o mod espera meio segundo e verifica de novo. Se continuar ausente, tenta restaurar a cópia daquela partida. Cada jogo tem seu próprio arquivo de controle, `auto_restore.flag`. Ao voltar ao menu, o mod usa esse registro para conferir o resultado da recuperação e só tenta restaurar de novo se o arquivo estiver ausente.

> A detecção depende do desaparecimento do arquivo. Uma exclusão manual durante a partida pode acionar a restauração. Se o jogo fechar antes da confirmação, pode ser necessário restaurar a cópia pelo painel.

## Onde ficam os saves e os backups

No Windows, cole `%USERPROFILE%\AppData\LocalLow\Amistech` na barra de endereços do Explorador de Arquivos. Os caminhos abaixo partem dessa pasta.

| Jogo | Pasta do save | Arquivo principal | Pasta de cópias |
| --- | --- | --- | --- |
| MSC | `My Summer Car` | `defaultES2File.txt` | `BackupSave\MSC BackupSave` |
| MWC | `My Winter Car` | `savefile.txt` | `BackupSave\MWC BackupSave` |

Dentro da pasta de cópias de cada jogo, o mod usa **`Backups`** para as cópias automáticas. O limite padrão é **50**. Escolha de 1 a 100 ou use **0** para manter todas. Ao criar um novo backup, o mod remove os mais antigos que ultrapassarem o limite. Também é possível incluir o primeiro nome do personagem no início do nome do backup.

### Idioma e pasta dos pontos de restauração

O mod detecta a tradução brasileira ao carregar o menu e cria a pasta de pontos no idioma da interface.

| Tradução detectada no jogo atual | Idioma | Pasta dos pontos |
| --- | --- | --- |
| `MSC_Localization_Core_BR` no MSC ou `MWC_Localization_Core_BR` no MWC | Português | `Ponto de Restauração` |
| Sem a tradução do jogo atual | Inglês | `Restoration Point` |

Se você trocar de idioma, os próximos pontos e importações vão para a pasta do idioma ativo. O painel continua lendo as duas pastas, sem mover os arquivos anteriores.

### O que entra no ZIP

Os backups automáticos e os pontos criados pelo painel incluem **todo o conteúdo da pasta do save do jogo atual**, com a estrutura de subpastas. Isso inclui arquivos de mods, pastas vazias, arquivos sem extensão, `Mods`, DLLs e até outros ZIPs que estejam dentro do save. Quanto maior a pasta, mais tempo e espaço as cópias podem exigir.

O mod também inclui as configurações externas do **SatsumaTurboCharger** no MSC e do **MwcTurbocharger** no MWC quando o respectivo mod está carregado e a pasta existe. O MSCLoader informa o caminho da instalação ativa. Configurações que já estão dentro do save entram uma única vez.

Ao restaurar, arquivos de mods com o mesmo caminho voltam à versão da cópia. Arquivos adicionais de mods que existem apenas na pasta atual do save permanecem no lugar. O BackupSave também aceita cópias antigas em pastas.

## Importação

### Usar o save do MSC para começar uma partida no MWC

1. Abra **BACKUPS** no **My Winter Car**. A opção **IMPORTAR SAVE DO MY SUMMER CAR** aparece quando o mod encontra o save do MSC.
2. Clique em **IMPORTAR SAVE DO MY SUMMER CAR**. Se já houver `savefile.txt` no MWC, o mod cria um backup automático com o prefixo `MWC-Backup` antes de substituir os dados. Se a cópia de segurança falhar, a importação é cancelada.
3. Aguarde a confirmação no painel. **CONTINUAR** fica desativado e **BACKUPS** se reposiciona. Feche o painel e selecione **NOVO JOGO** para que o MWC use os dados importados.

Essa operação preserva o save original do MSC. Os arquivos que podem ser copiados são `defaultES2File.txt`, `graveyard.txt`, `items.txt`, `notepad.txt`, `options.txt` e `trophies.txt`. Na primeira importação, o mod preserva arquivos já existentes, como `options.txt`. Se detectar uma importação pendente ou dados incompletos no MWC, bloqueia uma nova cópia.

Para voltar à partida anterior do MWC, restaure o `MWC-Backup` correspondente enquanto ele estiver disponível. Essa cópia conta para o limite de backups automáticos.

### Importar backups de outros mods

**Importe apenas cópias de confiança.** Elas podem conter DLLs que o jogo carregará após a restauração.

Quando encontra cópias externas, o painel oferece **IMPORTAR PONTOS DE RESTAURAÇÃO**. O mod procura pastas e ZIPs com o arquivo principal do jogo na raiz da cópia. Os caminhos abaixo são relativos a `Amistech`.

| Origem | MSC | MWC |
| --- | --- | --- |
| SaveBackuper | `Backup` | — |
| MSC/MWC Save Backup Manager | `My Summer Car\backups` | `My Winter Car\backups` |
| MSC AutoBackup | `Backup\MSC_Backup` | `Backup\MWC_Backup` |
| Pontos do AutoBackup | `RestorePoints\MSC_RestorePoints` | `RestorePoints\MWC_RestorePoints` |

A importação mantém os originais e adiciona as cópias à lista de pontos. O save em uso só muda quando você restaura um ponto. O painel mostra quantas cópias foram importadas, quantas já existiam e quantas falharam. Cópias de mesmo nome e conteúdo são ignoradas. Se o conteúdo for diferente, o mod acrescenta um sufixo numérico.

## Se uma operação falhar

- **Falha ao criar um backup** — Confira o espaço livre e o arquivo principal. O mod usa o leitor ES2 do jogo para verificar os registros e a presença de `PlayerFirstName`. Um save incompleto ou antigo sem esse campo pode ser recusado. O ZIP só recebe o nome definitivo depois que o mod confere o índice e confirma que o tamanho e a data de modificação do arquivo principal permaneceram iguais.
- **Falha ao restaurar** — Confira se há arquivos em uso, links simbólicos ou junções. O mod prepara e valida os dados em uma pasta temporária antes de substituir os arquivos. Se a troca falhar, tenta devolver os originais.
- **Falha ao recuperar os originais** — O console indica uma pasta `Amistech\BackupSave-<identificador>`. Antes de iniciar outra partida, feche o jogo e guarde uma cópia dessa pasta. Os arquivos anteriores ficam em `originals`. A pasta `stage` contém os dados que ainda não foram instalados.

## Compilação

Para compilar o mod, use o MSBuild do Visual Studio com .NET Framework 3.5 e pelo menos um dos jogos com MSCLoader instalado. O projeto usa as bibliotecas da pasta `Managed` do jogo para manter a compatibilidade com o Mono da Unity. Ele procura primeiro o MWC e depois o MSC.

No Developer PowerShell do Visual Studio, execute o comando na raiz do projeto.

```powershell
MSBuild.exe BackupSave.sln /t:Rebuild /p:Configuration=Release
```

A saída fica em `bin\Release\BackupSave.dll`. As opções abaixo são independentes.

| Opção | Efeito |
| --- | --- |
| `/p:DeployToGames=true` | Copia a DLL para a pasta `Mods` de cada jogo encontrado na biblioteca configurada. |
| `/p:SteamCommon="D:\SteamLibrary\steamapps\common"` | Usa outra biblioteca da Steam. |
| `/p:GameManaged="...\Managed"` | Escolhe diretamente a pasta de bibliotecas usada na compilação. |

## Versão

**2.1.0**

Baseado originalmente no SaveBackuper por AnimeForevere.
