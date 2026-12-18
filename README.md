<img src="docs/icone.png" alt="Ícone do programa: uma lupa branca em fundo preto" width="96">

# Analisador de armazenamento

Programa para Windows que mostra o que está ocupando espaço em qualquer pasta ou disco.

## Como usar

1. Baixe `AnalisadorDeArmazenamento-v1.3.exe` na [página de releases](https://github.com/GuiTurati/analisador-de-armazenamento/releases/latest) e abra. Não precisa instalar.
2. Clique em **Selecionar pasta** e escolha uma pasta ou um disco. Uma barra mostra o andamento, e dá para cancelar a qualquer momento.
3. Veja o resultado em **Árvore** ou em **Mapa**.

Requer Windows 10 (versão 1903 ou mais nova) ou Windows 11. O programa só lê: nunca apaga nem altera arquivos.

O programa não tem assinatura digital, então o Windows pode mostrar um aviso na primeira vez que você abrir.

## Escaneamento

Enquanto o programa escaneia, a tela mostra a mensagem "Escaneando…" com a barra de progresso, e o rodapé conta os itens e o espaço já somado. A porcentagem é uma estimativa, porque o total de pastas só é conhecido no fim: ela pode andar mais devagar em alguns trechos.

![Escaneamento do disco C: em andamento, com a barra de progresso](docs/escaneando.png)

## Árvore

Mostra pastas e arquivos, do maior para o menor. Pastas sem permissão de leitura ficam em cinza no fim da lista, sem tamanho. Passe o mouse no "–" para ver o aviso.

![Árvore de pastas e arquivos, com duas pastas protegidas em cinza no fim](docs/arvore.png)

Clique com o botão direito em uma pasta para:

- **Abrir pasta:** abre a pasta no Explorador de Arquivos.
- **Escanear só esta pasta:** faz um novo escaneamento só dela, que substitui o resultado na tela.

![Menu do botão direito em uma pasta da árvore](docs/menu.png)

## Mapa

Mostra só pastas e subpastas: quanto maior o bloco, mais espaço a pasta ocupa. Clique em uma pasta para entrar nela e em **Voltar um nível** para sair.

![Mapa de pastas em blocos proporcionais ao tamanho](docs/mapa.png)

## Disco inteiro

Ao escanear um disco inteiro, o programa mostra também o espaço em uso informado pelo Windows e quanto dele não pôde ser identificado, como pastas sem permissão e dados internos do sistema.

![Escaneamento do disco C: com o total do programa e o espaço em uso informado pelo Windows](docs/disco.png)

## O que o tamanho significa

É o **tamanho em disco**, ou seja, o espaço realmente ocupado:

- Arquivos compactados pelo Windows contam pelo tamanho já compactado; os demais, pelo tamanho normal.
- Um mesmo arquivo que aparece em mais de uma pasta (link físico) conta uma vez só; nas outras aparece como "link, já contado". Cópias de verdade contam inteiras.
- Atalhos internos do Windows para outras pastas (junções e links simbólicos) não são seguidos.
- Arquivos do OneDrive que estão só na nuvem contam quase zero e não são baixados.
- Se alguma pasta não puder ser lida, o rodapé avisa que o total está incompleto.

## Novidades

- **1.3:** barra de progresso e mensagem durante o escaneamento, menu do botão direito nas pastas da árvore e ícone próprio.
- **1.2:** espaço em uso informado pelo Windows ao analisar um disco inteiro.
- **1.1:** links físicos contam uma vez só, pastas protegidas em cinza no fim da lista e versão no nome do `.exe`.
- **1.0:** primeira versão, com árvore e mapa.

## Compilar

Execute `build.cmd`. Ele usa o compilador C# que já vem no Windows, roda os testes e gera `bin\AnalisadorDeArmazenamento-v1.3.exe`.
