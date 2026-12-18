# Analisador de armazenamento

Programa para Windows que mostra o que está ocupando espaço em qualquer pasta ou disco.

![Árvore de pastas e arquivos](docs/arvore.png)

![Mapa de pastas](docs/mapa.png)

## Como usar

1. Baixe `AnalisadorDeArmazenamento.exe` na página de releases e abra. Não precisa instalar.
2. Clique em **Selecionar pasta** e escolha uma pasta ou um disco.
3. Veja o resultado em **Árvore** (pastas e arquivos) ou em **Mapa** (só pastas). No mapa, clique em uma pasta para entrar nela.

Requer Windows 10 (versão 1903 ou mais nova) ou Windows 11. O programa só lê: nunca apaga nem altera arquivos.

## O que o tamanho significa

É o **tamanho em disco**, ou seja, o espaço realmente ocupado:

- Arquivos compactados pelo Windows contam pelo tamanho já compactado; os demais, pelo tamanho normal.
- Arquivos do OneDrive que estão só na nuvem contam quase zero e não são baixados.
- Atalhos internos do Windows para outras pastas (junções e links simbólicos) não são seguidos.
- Pastas sem permissão de leitura são puladas, e o rodapé avisa que o total está incompleto.
- Arquivos com links físicos contam uma vez para cada nome. Por isso, o total de um disco inteiro pode ficar um pouco diferente do mostrado pelo Windows.

## Compilar

Execute `build.cmd`. Ele usa o compilador C# que já vem no Windows, roda os testes e gera `bin\AnalisadorDeArmazenamento.exe`.
