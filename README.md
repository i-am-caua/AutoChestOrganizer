# Organizador Automático de Baús (Auto Chest Organizer)

Mod de organização automática de baús, bancos pessoais e mochila para **Terraria Mobile** usando **Bunny Loader** (formato **v3 / C# .NET 10**).

## Requisitos

- **Terraria Mobile** instalado (compatível com a versão suportada pelo Bunny Loader — `1.4.5.8.6`).
- **Bunny Loader 0.5.14+** (pacote Android `com.bunnyloader.potatolabs`, que executa mods em C# no formato `blVersion: 3`).
  - *Nota:* versões antigas do Bunny Loader (`<= 0.4.0`) usavam JavaScript (`blVersion: 2`) e não carregam mods atuais em C#.

## Como instalar no celular

1. Baixe o arquivo [`dist/AutoChestOrganizer-1.3.0.bl`](dist/AutoChestOrganizer-1.3.0.bl) para o seu celular Android.
2. Abra o **Bunny Loader**.
3. Vá até a aba **Pacotes (Packages)** → toque em **Importar pacote (Import package)**.
4. Selecione `AutoChestOrganizer-1.3.0.bl` e ative o mod.
5. Inicie o Terraria pelo Bunny Loader.
   - Na **primeira vez**, o Bunny Loader compilará os arquivos `.cs` diretamente no celular usando Roslyn (leva alguns segundos apenas uma vez; depois o `.dll` fica em cache).

## O que o mod faz

- **Auto-ordenação ao abrir e fechar:** baús do mundo, Cofrinho, Cofre, Forja do Defensor e Cofre do Vazio são organizados automaticamente.
- **Nomeação automática inteligente:** dá nome aos baús sem nome conforme o conteúdo (ex.: `Minérios`, `Poções`, `Minérios e Blocos`, `Misto`), no idioma do jogo (PT-BR/EN), com limite de 29 caracteres. Atualiza automaticamente apenas nomes gerados pelo próprio mod; nomes personalizados ficam protegidos (a menos que você use `/org nomear forcar`), e baús com `#ignore` nunca são renomeados.
- **Depósito inteligente (inclusive em baús vazios):** envia itens da mochila (**slots 10–49**) para baús próximos seguindo esta prioridade:
  1. **Tag no nome do baú** (ex.: `Minérios`, `Poções`, `Blocos`, `Armas`, `Ores`, `Potions`). Aceita acentos ou sem acentos e mais de uma categoria por baú (ex.: `Minérios e Barras`).
  2. **Baú que já contém o mesmo item** (empilha nos stacks parciais primeiro).
  3. **Categoria dominante** do baú.
  4. **Baús vazios ou mesma família** — mesmo no início do jogo com baús vazios e sem nome, agrupa por família (`Combate/Equipamentos`, `Consumíveis`, `Mineração/Materiais`, `Construção/Decoração`) sem tocar em baús com nome personalizado ou `#ignore`.
- **Botão `Sala` completo:** com um toque, guarda todos os itens soltos da mochila nos baús próximos, consolida pilhas divididas, ordena e nomeia todos os baús automaticamente.
- **Segurança total dos itens:**
  - Nunca mexe na **barra rápida (hotbar 0–9)**, **moedas (50–53)** nem **munição (54–57)**.
  - Mantém **itens favoritados** exatamente no mesmo slot.
  - Preserva **prefixos**, dados de **ModItems** (`GetItem`/`SetItem`) e o limite `short.MaxValue` dos baús do mundo.
  - Adicione `#ignore`, `!ignore`, `#lock`, `!trancar` ou `#fixo` ao nome de um baú para protegê-lo.
- **Interface pensada para celular:**
  - **Extensão compacta no menu nativo Ferramentas/Quick Stack** do inventário: fica 100% oculta no inventário normal e só aparece ao abrir o popup de Ferramentas/Quick Stack (`Organizar`, `Depositar`, `Sala`, `Nomear` e botão `Ocultar`).
  - **3 botões nativos** que podem ser adicionados aos **Controles Touch** (`Organizar Baús`, `Depósito Inteligente`, `Ordenar Mochila`).
  - **Configuração via `ModConfig`** no menu de pausa (modo de ordenação, direção, auto-nomeação, auto-depósito periódico, raio, visibilidade da extensão e sons).

## Comandos (`/org`)

| Comando | Ação |
| --- | --- |
| `/org` ou `/org sala` | Guarda a mochila nos baús próximos, consolida, ordena e nomeia tudo |
| `/org bau` | Organiza o baú ou banco aberto |
| `/org mochila` | Organiza a mochila (slots 10–49) |
| `/org depositar` | Depósito inteligente da mochila para os baús próximos (inclusive vazios) |
| `/org consolidar` | Consolida pilhas divididas entre baús próximos e ordena tudo |
| `/org nomear [forcar]` | Nomeia baús próximos pelo conteúdo (`forcar` sobrescreve nomes manuais) |
| `/org menu [mostrar\|ocultar]` | Mostra ou oculta a extensão no menu Ferramentas/Quick Stack |
| `/org tags` | Mostra todas as tags de categoria aceitas no nome do baú |
| `/org ajuda` | Exibe a lista de comandos |

## Tags de nome de baú (exemplos)

- `Armas` / `Weapons` / `Espadas` / `Arcos`
- `Ferramentas` / `Tools` / `Picaretas`
- `Armadura` / `Armor`
- `Acessórios` / `Accessories`
- `Vaidade` / `Tintas` / `Vanity` / `Dyes`
- `Munição` / `Iscas` / `Ammo` / `Bait`
- `Poções` / `Comida` / `Potions` / `Food`
- `Montarias` / `Pets` / `Ganchos`
- `Minérios` / `Barras` / `Ores` / `Bars`
- `Blocos` / `Paredes` / `Blocks` / `Walls`
- `Móveis` / `Decoração` / `Furniture` / `Tochas`
- `Materiais` / `Drops` / `Gemas` / `Ervas` / `Materials`
- `Moedas` / `Coins` / `Tesouro`
- `Outros` / `Misc` / `Diversos`
- `#ignore` / `!trancar` / `#fixo` (ignora o baú)

## Multiplayer

- **Singleplayer e Host:** todos os recursos funcionam em todos os baús próximos.
- **Cliente multiplayer:** o mod organiza com segurança o baú aberto, seus bancos pessoais e sua mochila, ignorando baús fechados do servidor (pois o cliente não possui o conteúdo deles).

## Estrutura do projeto

- `mod/` — código-fonte exato do pacote `.bl` (formato 3)
- `tools/generate_icon.py` — gerador do ícone pixel-art `128x128`
- `tools/pack.py` — validador e empacotador determinístico `.bl`
- `tests/AutoChestOrganizer.Tests/` — compilação de verificação (.NET 10 com warnings-as-errors) e testes unitários
- `dist/AutoChestOrganizer-1.3.0.bl` — pacote pronto para importar no Bunny Loader
