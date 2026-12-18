# Analisador de armazenamento

Programa para Windows (C# 5, WPF, .NET Framework 4.8) que mostra o tamanho em disco de qualquer pasta, em árvore e em mapa.

## Regras
- Sempre atualizar o `README.md` em toda versão, com as informações e as imagens novas:
  - explicar o que mudou nas seções e na lista "Novidades", e trocar a versão no nome do `.exe`;
  - refazer as imagens de `docs/` (`arvore.png`, `menu.png`, `mapa.png`, `disco.png`, `escaneando.png`) que ficaram diferentes do programa e incluir uma nova quando houver tela ou recurso novo;
  - usar capturas do programa de verdade, com pastas de demonstração, sem nomes de arquivos pessoais.
- Textos do programa, README, commits e notas de release em português do Brasil.
- O programa só lê: nunca apaga, move ou altera arquivos do usuário.
- Não criar uma branch para cada versão: fazer os commits direto na `main`.
- Compilar só com o que já vem no Windows, sem instalar SDK nem pacotes. O compilador é o C# 5: sem `$""`, `?.`, `nameof` ou `=>` em membros.

## Decisões do produto
- **Tamanho** é sempre o espaço em disco: arquivo compactado conta já compactado, arquivo normal conta o normal. Vale para a compactação do NTFS e para a de sistema (CompactOS).
- **Link físico** conta uma vez só; os outros nomes aparecem com 0 B e "(link, já contado)". Reconhecer pela identidade do arquivo, nunca por nome ou conteúdo: uma cópia idêntica conta inteira.
- **Árvore** mostra pastas e arquivos, do maior para o menor.
- **Mapa** mostra só pastas e subpastas, dois níveis por vez. Arquivos soltos viram área vazia.
- **Pastas sem acesso** ficam no fim da pasta em que estão, em cinza um pouco transparente e sem tamanho. Passar o mouse onde ficaria o tamanho mostra o aviso do rodapé.
- **Disco inteiro**: abaixo do total, uma linha mostra o espaço em uso informado pelo Windows e quanto não pôde ser identificado. Em pasta comum, ela não aparece.
- Junções e links simbólicos não são seguidos.
- **Progresso**: pastas lidas ÷ descobertas. É estimativa e a barra nunca recua.
- **Botão direito** na árvore: só em pastas, com "Abrir pasta" e "Escanear só esta pasta".
- **Ícone**: lupa branca em fundo preto (`src/icone.ico`, e `docs/icone.png` no README).
- A interface diz "escanear", não "analisar".

## Compilar e testar
`build.cmd` roda os testes (`tests/Tests.cs`) e só gera o programa se todos passarem. Lógica nova precisa de teste ali.

## Publicar uma versão
1. Mudar `VERSION` em `build.cmd`, o único lugar com a versão. Ela vai no nome do arquivo: `AnalisadorDeArmazenamento-vX.Y.exe`.
2. Atualizar o `README.md`.
3. Compilar a partir de uma cópia limpa do repositório e anexar esse `.exe` à release `vX.Y`.

O nome usa hífen porque o GitHub troca espaços por pontos nos anexos.

O histórico das decisões está em `docs/projeto.md`.
