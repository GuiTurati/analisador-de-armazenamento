# Analisador de armazenamento: resumo do projeto

Data: 2026-12-17. Status: aprovado, versão 1.3.

## Objetivo
Programa para Windows em que se escolhe qualquer pasta ou disco e se vê o que está ocupando espaço, em hierarquia.
Motivo: descobrir o que está pesando para liberar espaço.

## Decidido com o usuário
- Visualização em **árvore**, com pastas, subpastas e arquivos (`esbocos/interface-arvore.png`).
- Visualização em **mapa**, só com pastas e subpastas, sem arquivos (`esbocos/interface-mapa-pastas.png`).
- Os tamanhos são "em disco", não o tamanho nominal do arquivo.
- C# (proposto por mim, aceito sem objeção).

## Escolhas do projeto, aprovadas com o resumo
- Árvore e mapa em ordem do maior para o menor.
- O mapa mostra dois níveis por vez. Clicar numa pasta entra nela; um botão volta ao nível acima.
- Arquivos soltos, direto numa pasta, contam no tamanho dela. No mapa aparecem como área vazia da pasta, sem nome.
- "Analisar de novo" vira "Cancelar" durante a análise, e o rodapé mostra o andamento. A janela não trava.
- Pastas sem permissão são puladas e contadas no rodapé, com aviso de total incompleto.
- Atalhos internos do Windows para outras pastas (junções e links simbólicos) não são seguidos.
- Arquivos do OneDrive que estão só na nuvem contam o que ocupam localmente, sem serem baixados.

## Fora do escopo
Apagar, mover ou alterar arquivos (o programa só lê), exportar, histórico, tema escuro, busca.

## Formas consideradas
| Forma | Prós e contras |
|---|---|
| **C# + WPF com .NET Framework 4.8 (recomendada)** | O compilador e o WPF já estão neste PC, nada a instalar, `.exe` pequeno. Limitada a uma versão mais antiga do C#. |
| C# + WPF com .NET atual | Linguagem mais nova, mas exige instalar o SDK e gera um `.exe` maior ou dependente do runtime. |
| Python | Código simples, mas mais lento em pastas grandes e mais chato de distribuir. |

## Pronto quando
- Uma pasta de teste com tamanhos conhecidos dá o resultado esperado em um teste automático.
- Para uma pasta real, o total fica próximo de "Tamanho em disco" nas Propriedades do Windows.
- Árvore, mapa, cancelamento e pasta sem permissão foram conferidos no programa aberto.

## Mudanças na 1.1, pedidas pelo usuário
- Links físicos contam uma vez só; cópias de verdade continuam contando inteiras.
- Pastas sem acesso ficam no fim, em cinza e sem tamanho, com o aviso do rodapé ao passar o mouse.
- A versão faz parte do nome do `.exe`.

## Mudança na 1.2, pedida pelo usuário
- Ao analisar um disco inteiro, mostrar também o espaço em uso informado pelo Windows e a diferença.

## Mudanças na 1.3, pedidas pelo usuário
- Mensagem "Escaneando…" e barra de progresso. A porcentagem é pastas lidas ÷ pastas descobertas, a estimativa que melhor acompanhou o tempo no disco C:. Dividir o progresso igualmente entre as subpastas saltava para 93% e parava.
- Botão direito em uma pasta da árvore: abrir no Explorador ou escanear só ela.
- Ícone: lupa branca em fundo preto (`src/icone.ico`).
- A interface passou a dizer "escanear" em vez de "analisar".
