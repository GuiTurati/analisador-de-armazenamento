# Analisador de armazenamento

Programa para Windows que mostra o que está ocupando espaço em qualquer pasta ou disco.

![Árvore de pastas e arquivos](docs/arvore.png)

![Mapa de pastas](docs/mapa.png)

## Como usar

1. Baixe o `.exe` mais recente na página de releases e abra. Não precisa instalar.
2. Clique em **Selecionar pasta** e escolha uma pasta ou um disco.
3. Veja o resultado em **Árvore** (pastas e arquivos) ou em **Mapa** (só pastas). No mapa, clique em uma pasta para entrar nela.

Requer Windows 10 (versão 1903 ou mais nova) ou Windows 11. O programa só lê: nunca apaga nem altera arquivos.

## O que o tamanho significa

É o **tamanho em disco**, ou seja, o espaço realmente ocupado:

- Arquivos compactados pelo Windows contam pelo tamanho já compactado; os demais, pelo tamanho normal.
- Arquivos do OneDrive que estão só na nuvem contam quase zero e não são baixados.
- Atalhos internos do Windows para outras pastas (junções e links simbólicos) não são seguidos.
- Pastas sem permissão de leitura aparecem em cinza no fim da lista, sem tamanho, e o rodapé avisa que o total está incompleto.
- Ao analisar um disco inteiro, o programa mostra também o espaço em uso informado pelo Windows e quanto dele não pôde ser identificado, como pastas sem permissão e dados internos do sistema.
- Um mesmo arquivo que aparece em mais de uma pasta (link físico) conta uma vez só; nas outras aparece como "link, já contado". Cópias de verdade contam inteiras.

## Compilar

Execute `build.cmd`. Ele usa o compilador C# que já vem no Windows, roda os testes e gera `bin\AnalisadorDeArmazenamento v1.2.exe`.
