# Testes e TDD

O projeto é desenvolvido com **TDD**: o teste vem antes do código. A regra para os agentes está no `AGENTS.md`; este documento explica a suíte e como trabalhar com ela.

## Rodando

```bash
dotnet test tests/PaperWindow.Tests
```

A suíte roda em menos de um segundo e **não depende de nada instalado além do SDK**: não abre janelas, não toca no registro, nos cursores, no `%APPDATA%` nem no Windows Terminal do usuário. Pode rodar com o Paper Window aberto.

## Estrutura

- `tests/PaperWindow.Tests/`: projeto xUnit (`net10.0-windows`, porque usa `System.Drawing` e `Keys` do WinForms).
- O projeto principal expõe os tipos `internal` para ele com `InternalsVisibleTo` e **exclui** `tests\**` da compilação do app (`Compile Remove` em `PaperWindow.csproj`). Sem isso, o app compilaria os testes junto.
- Não há arquivo `.sln` de propósito: com um `.sln` e o `.csproj` na mesma pasta, `dotnet build`/`dotnet publish` sem argumentos falham por ambiguidade. Por isso o comando de teste aponta para o projeto de testes.
- `TempDir`: pasta temporária descartável. Todo teste que precisa de arquivo usa ela.

## O que está coberto

| Arquivo de teste | Comportamento coberto |
|---|---|
| `SettingsTests` | Agenda dia/noite (inclusive noite que passa da meia-noite e horários iguais), rascunho × perfil salvo, nomes únicos, adicionar/renomear/excluir perfil e o efeito disso na agenda, importação |
| `SettingsFileTests` | Gravar e ler o `settings.json`, migrações de arquivos antigos, correção de valores inválidos, nomes repetidos, atalho inválido, horários, erros de JSON |
| `ProfileTests` | Valores padrão, `Clone`, `CopyLookFrom`, `SameLook` e `Normalize`. Usa reflexão: **falha se alguém adicionar uma opção ao perfil e esquecer de incluí-la em `CopyLookFrom` ou `SameLook`** |
| `HotkeyTests` | Texto ⇄ combinação, regras de validade, modificadores Win32 |
| `ColorEffectsTests` | Ids estáveis, matriz de cada efeito (preto vira tinta, branco vira papel), luz azul, brilho, `Transform` |
| `PaperTextureTests` | Ids estáveis, tamanho, repetição do tile a cada 512 px, determinismo, alfa máximo e cor do grão |
| `InkTests` | Pingo (raio, força, tempo de vida), filtro 1€, `Stroke` (pontos, soltar, pressão, expirar), curva suave e o `Render` da camada de tinta |
| `CursorThemeTests` | Ids estáveis, paleta sob o filtro, desenho de cada estilo e do cursor de texto |
| `AppVersionTests`, `UpdateCheckerTests` | Versão do programa, leitura e comparação de versões, resposta do GitHub (inclusive URLs não confiáveis), cada estado da verificação com um download falso, frequência e "avisar uma vez por versão" |
| `TerminalThemeTests` | Gravação do par de esquemas no `settings.json` do terminal (backup, idempotência, comentários, arquivo inválido), lista de esquemas |

Os testes de **ids estáveis** protegem o que fica gravado nos arquivos dos usuários: renomear um id (`pena`, `eink`, `fibras`...) reinicia silenciosamente o perfil de quem já salvou.

## O que não está coberto (e por quê)

Fica de fora o que é casca fina sobre o Windows e só se verifica usando o programa:

- `PaperContext` (orquestração, timers, bandeja) e `SettingsForm`/`NameDialog` (formulários);
- `HotkeyManager` (registro real do atalho), `WindowsTheme` e `Startup` (registro do Windows), `CursorTheme.Apply`/`Restore` (cursores do sistema), `LayeredWindow` e `Native` (APIs Win32).

A regra para não deixar esse buraco crescer: **regra de negócio nunca mora nessas classes**. Se uma delas precisa decidir algo, extraia a decisão para uma função pura e teste-a. Foi assim com o `TerminalTheme`, cujos métodos `Apply` e `SchemeNames` recebem a lista de arquivos por parâmetro: o app passa os arquivos reais, os testes passam arquivos temporários.

## Como trabalhar (TDD)

1. **Vermelho:** escreva o teste do comportamento novo e rode. Ele precisa **falhar** (ou nem compilar, se a função ainda não existe) pelo motivo certo. Um teste que passa de primeira não provou nada.
2. **Verde:** o mínimo de código para passar.
3. **Refatorar:** limpe com a suíte verde.
4. Antes de terminar, rode a suíte inteira.

Para corrigir um bug, o primeiro passo é um teste que o reproduz.

### Verificando que um teste vale alguma coisa

Quando o teste passa de primeira (comum ao cobrir código que já existe), quebre o código de propósito e veja o teste falhar. Foi o que se fez ao montar a suíte: remover `InkDrop` de `CopyLookFrom`, fazer `IsNight` não atravessar a meia-noite e renomear o id `pena` derrubaram os testes certos. Depois da checagem, **desfaça a quebra** (`git checkout -- arquivo`, se ele não tinha outras alterações).

## Armadilhas

- **Reflexão em `ProfileTests`:** o teste varia cada propriedade por tipo (`bool`, `int`, `string`). Uma propriedade de outro tipo faz o teste dizer que não sabe variá-la: acrescente o caso em `Different`.
- **Hora e arquivos reais:** funções que leem o relógio, o registro ou caminhos fixos não são testáveis. Receba o horário ou o caminho por parâmetro.
- **GDI+:** `Bitmap` e `Graphics` funcionam no teste porque o projeto é `net10.0-windows`. Os testes só rodam no Windows.
