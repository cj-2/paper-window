# Versão e aviso de atualização

O programa sabe a própria versão e avisa quando existe uma versão nova no GitHub. **Ele só avisa: não baixa nem instala nada.** Quem atualiza é o usuário, baixando o zip do release (veja "Atualizando" no `README.md`).

## De onde vem a versão — `AppVersion.cs`

- Um **release** recebe a versão da tag do git: o workflow `release.yml` roda `dotnet publish -p:Version=1.2.3` a partir da tag `v1.2.3`.
- Qualquer outra compilação (a sua, local, em `publish\`) usa a versão de desenvolvimento `0.0.0-dev`, definida em `PaperWindow.csproj`. **Uma build de desenvolvimento nunca é avisada de atualização** (`IsNewer` devolve falso): senão o seu próprio exe local viveria pedindo para atualizar.
- `AppVersion.Current` lê o `AssemblyInformationalVersion` e tira o `+commit` que o SDK acrescenta. `Display` mostra "desenvolvimento" no lugar de `0.0.0-dev`.

Onde o usuário vê a versão: dica da bandeja ("Paper Window 1.2.3" ou "Paper Window (dev)"), aba **Geral** da janela de configurações, e nas mensagens da verificação.

## A verificação — `UpdateChecker.cs`

1. Faz `GET https://api.github.com/repos/cj-2/paper-window/releases/latest` (a constante `Repo` guarda o repositório). O `releases/latest` ignora rascunhos e pré-lançamentos.
2. Lê `tag_name` e `html_url` (`TryParseRelease`). A página só é aceita se for `https://github.com/...` (`IsSafeUrl`), porque ela é aberta no navegador do usuário.
3. Compara as versões como **números** `major.minor.patch` (`1.10.0` é maior que `1.9.0`; `1.0` e `1.0.0` são iguais; sufixos como `-beta` e `+commit` são ignorados).
4. Devolve um `UpdateResult` com um destes estados:

| Estado | Quando | Mensagem ao verificar à mão |
|---|---|---|
| `Available` | Existe versão maior | Oferece abrir a página de download |
| `UpToDate` | Mesma versão ou mais nova | "Você está na versão mais recente" |
| `Development` | Build de desenvolvimento | Mostra a última versão publicada |
| `NoRelease` | GitHub respondeu 404 (nenhum release ainda) | "Ainda não há nenhuma versão publicada" |
| `Failed` | Sem rede, timeout, outro erro HTTP, resposta ilegível | "Não foi possível verificar agora" |

O download é uma função injetada no construtor (`Func<CancellationToken, Task<string>>`): os testes respondem JSON falso, sem rede. `ForGitHub` monta o checker real, com `HttpClient` estático, timeout de 10 s e `User-Agent: PaperWindow/<versão>`.

### Privacidade

A requisição não leva nenhum dado do usuário: só o nome e a versão do programa no `User-Agent` (o GitHub exige um User-Agent). Ela existe porque o aviso vem **ligado por padrão**; quem não quiser desmarca "Avisar quando houver versão nova" na aba Geral. A verificação manual ("Verificar atualizações..." na bandeja ou "Verificar agora" na janela) funciona mesmo com o aviso desligado.

## Quando roda — `PaperContext`

- **Automática:** o `_scheduleTimer` (30 s) chama `MaybeCheckForUpdates()`. Ela só consulta se: a opção está ligada, passaram 60 s desde a abertura (não disputa recursos com o login), não há outra verificação em curso, e a última verificação bem-sucedida foi há 24 h ou mais (`ShouldCheck`, com `Settings.LastUpdateCheck`).
- **Falha automática** (ex.: sem internet): não grava `LastUpdateCheck`; o `_updateRetryAfter` em memória segura a próxima tentativa por 1 h, para não bater na API a cada 30 s.
- **Aviso:** se há versão nova e ela ainda não foi anunciada (`ShouldNotify`, com `Settings.LastNotifiedVersion`), mostra um balão na bandeja. Clicar nele abre a página do release. O `_balloonUrl` só vale para esse balão, e é limpo ao fechar, para o clique em outros balões (como o do atalho em uso) não abrir nada.
- **Manual:** sempre mostra o resultado numa caixa de mensagem, mesmo sem novidade, e não depende de `LastNotifiedVersion`.
- A verificação é `async`: não trava a interface. Ao terminar, volta à thread da UI (o contexto do WinForms é capturado), então mexer em `_settings`/`_tray` é seguro.

## Configurações novas (`Settings`)

| Campo | Padrão | Para quê |
|---|---|---|
| `CheckForUpdates` | `true` | Liga/desliga o aviso automático |
| `LastUpdateCheck` | `null` | Quando a última verificação funcionou (UTC) |
| `LastNotifiedVersion` | `""` | Última versão anunciada; o balão aparece uma vez por versão |

São opções gerais: a importação de perfis não as altera.

## Lançando uma versão

```bash
git tag v1.1.0
git push origin v1.1.0
```

O workflow de release roda os testes, publica o exe com a versão da tag e cria o release no GitHub. Em seguida, quem estiver numa versão menor passa a ser avisado em até 24 h.
