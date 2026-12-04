# Integração com o Windows

Tudo que fala com o sistema operacional fica concentrado em poucos pontos. Este documento lista cada recurso do Windows usado, onde e por quê.

## P/Invoke — `Native.cs`

Única fonte das declarações `DllImport` e constantes Win32. Ao precisar de uma API nova, declare-a aqui.

| DLL | APIs | Usada em |
|---|---|---|
| `user32` | `UpdateLayeredWindow` (2 sobrecargas), `SetWindowPos`, `SetWindowDisplayAffinity` | `LayeredWindow` |
| `user32` | `RegisterHotKey`, `UnregisterHotKey`, `GetKeyState` | `HotkeyManager`, `Hotkey.WinKeyDown` |
| `user32` | `GetAsyncKeyState` | `Native.PrimaryButtonDown` → `InkLayer` |
| `user32` | `SetSystemCursor`, `SystemParametersInfo`, `GetSystemMetrics`, `CreateIconIndirect`, `GetIconInfo`, `DestroyIcon` | `CursorTheme` |
| `user32` / `gdi32` | `GetDC`, `ReleaseDC`, `CreateCompatibleDC`, `SelectObject`, `DeleteObject`, `DeleteDC` | `LayeredWindow.Present` |
| `magnification` | `MagInitialize`, `MagUninitialize`, `MagSetFullscreenColorEffect` | `PaperContext` |
| `user32` | `SendMessageTimeout` (declarada em `WindowsTheme.cs`) | `WindowsTheme.Set` |

`MAGCOLOREFFECT` carrega a matriz 5×5 (25 floats, linha por linha).

## Instância única

Só uma cópia roda por vez, e **a mais nova vence**: abrir o programa de novo (por exemplo, o exe de uma versão nova) fecha a cópia que já estava aberta e assume o lugar dela. Isso mora em `InstanceGuard.cs`.

Como funciona, quando uma segunda cópia abre:

1. Ela tenta o `Mutex` `Local\PaperWindow.SingleInstance`. Livre: segue em frente (caso normal).
2. Ocupado: sinaliza o evento nomeado `Local\PaperWindow.SingleInstance.Quit`. A cópia antiga, que escuta esse evento, chama `PaperContext.RequestExit()` (posta `ExitThread` na thread de UI) e fecha normalmente: restaura cursores, tira o filtro, remove o ícone da bandeja.
3. A nova **espera até 5 s** a antiga terminar. O mutex só é liberado quando a antiga encerra de verdade (no `Dispose` do guard, depois do `Application.Run`), então as duas nunca ficam ativas ao mesmo tempo.
4. Se a antiga não responde (uma versão de antes deste recurso, que só segura o mutex, ou uma janela de configurações que recusou fechar), a nova **encerra os outros `PaperWindow.exe` da mesma sessão do Windows** (`Program.KillOtherCopies`) e espera mais 5 s. Se ainda assim não conseguir, sai em silêncio.

Detalhes e armadilhas:

- Um mutex pertence à thread que o pegou, por isso o guard usa **uma thread de fundo própria** que fica com o mutex e escuta o evento durante toda a vida do programa.
- Cópia encerrada à força deixa o mutex "abandonado"; o guard trata isso como livre (`AbandonedMutexException`). O encerramento à força não restaura os cursores, mas a cópia nova faz isso ao abrir (`CursorTheme.Restore`), e o filtro de cor some junto com o processo.
- O nome do mutex é parâmetro de `InstanceGuard.Acquire`, para os testes usarem nomes únicos sem tocar no mutex do programa de verdade.
- Rodar uma versão **mais antiga** sobre uma mais nova também a troca: vale sempre a última aberta.

## Atalho global — `Hotkey.cs`

- **`Hotkey`** é um `record struct` (tecla + Ctrl/Alt/Shift/Win). Converte de/para texto (`"Ctrl+Alt+Win+P"`) com `TryParse`/`ToString`. Texto vazio é "sem atalho" (sucesso com `null`).
- **Validade (`IsValid`):** precisa de Ctrl, Alt ou Win, ou ser uma tecla F1–F24 sozinha (Shift sozinho roubaria a digitação normal); a tecla não pode ser um modificador.
- **`HotkeyManager`** herda de `NativeWindow` e cria uma **janela só de mensagens** (`HWND_MESSAGE`) para receber `WM_HOTKEY`. Registra com `MOD_NOREPEAT` (segurar a tecla não repete).
  - `Set(hotkey)` troca o atalho; `Failed` fica `true` se o registro falhar (normalmente outro programa já usa a combinação). `PaperContext` mostra um balão na bandeja ao iniciar; a janela de configurações mostra o aviso em vermelho.
  - `Suspend(bool)` libera temporariamente o atalho enquanto o usuário grava um novo.

## Cursores do sistema

`SetSystemCursor` troca o cursor até o logoff; `SPI_SETCURSORS` recarrega o esquema do usuário. Detalhes e cuidados em [mouse.md](mouse.md).

## Excluir da captura de tela

`SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` mantém a janela visível para o usuário, mas fora de prints, gravações e compartilhamento. Exige Windows 10 versão 2004 (build 19041). Em builds anteriores o mesmo valor se comportaria como `WDA_MONITOR` (caixa preta), então `LayeredWindow.SetCaptureExcluded` não faz nada nelas.

O **filtro de cor da Magnification** não é uma janela: aparecer ou não em capturas depende da ferramenta usada, e não há controle sobre isso.

## Tema claro/escuro — `WindowsTheme.cs`

Lê e grava, em `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`:

- `AppsUseLightTheme` (apps) e `SystemUsesLightTheme` (sistema): 1 = claro, 0 = escuro.

`Set(dark)` não faz nada se já estiver no modo pedido. Depois de gravar, envia `WM_SETTINGCHANGE` com `"ImmersiveColorSet"` por broadcast (com `SMTO_ABORTIFHUNG` e 1 s de limite), a mesma notificação do app Configurações, para Explorer, barra de tarefas e apps abertos se repintarem na hora. `PaperContext.SetWindowDark` engole erros de permissão/E/S, de modo que falhar aqui nunca derruba o app.

## Windows Terminal

`TerminalTheme.cs` faz o Windows Terminal acompanhar o modo claro/escuro do Windows. O Paper Window **não troca o esquema na hora da virada**: ele grava uma vez, no `settings.json` do terminal, o que o próprio terminal precisa para seguir o Windows:

```json
"theme": "system",
"profiles": { "defaults": { "colorScheme": { "light": "Tango Light", "dark": "Tango Dark" } } }
```

O terminal recarrega o arquivo sozinho e, daí em diante, troca de esquema sempre que o modo do Windows muda: pela agenda do Paper Window (`ScheduleWindowsTheme`), pelo menu da bandeja ou à mão nas Configurações do Windows. Por isso a opção só troca **nos horários** se a troca do tema do Windows também estiver ligada.

Detalhes:

- **Onde grava:** em cada `settings.json` encontrado (Store, Preview e instalação sem pacote). Só reescreve quando o arquivo ainda não diz exatamente isso.
- **Quando roda:** em `PaperContext.Apply()`, quando a chave `dia|noite` muda (`_terminalKey`), não a cada ajuste de slider. Desligar a opção **não desfaz** o que foi gravado.
- **Backup:** na primeira alteração guarda `settings.json.bak-paperwindow` ao lado do original (não sobrescreve um backup existente).
- **Comentários:** o arquivo é lido tolerando comentários e vírgulas sobrando, mas ao regravar os comentários se perdem e a indentação passa a ser de 2 espaços.
- **Perfis com `colorScheme` próprio** não são alterados, então não acompanham.
- **Erros** (arquivo bloqueado, sem permissão, JSON inválido) são ignorados em silêncio; o terminal é quem reclama de um arquivo inválido.

## Iniciar com o Windows — `Startup` (em `Settings.cs`)

Cria/remove o valor `PaperWindow` em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, apontando para `Environment.ProcessPath` (entre aspas). Por usuário, sem precisar de administrador.

**Ligada na primeira execução:** quando não existe `settings.json` (primeira vez no PC), `PaperContext` liga a opção, se `Startup.ShouldEnableOnFirstRun` permitir. Ela só liga se o exe estiver num lugar estável (`CanRegister`): um exe aberto de dentro de um zip roda em `%TEMP%\Temp1_nome.zip\`, pasta que o Windows apaga depois, e o registro apontaria para um arquivo inexistente. Depois da primeira execução o programa não liga a opção de novo, para respeitar quem desligar.

**Caminho acompanha o exe:** a chave guarda o caminho do exe que estava em uso quando a opção foi ligada. Se o programa foi atualizado ou movido para outra pasta, no login abriria a cópia antiga (ou nada, se ela foi apagada). Por isso, ao abrir, `PaperContext` chama `Startup.NeedsRepair(valor registrado, exe atual)` e, se a opção está ligada e aponta para outro exe, regrava o caminho com o do exe em execução. A regra é conservadora: nunca liga uma inicialização que está desligada, e não grava caminhos de `%TEMP%` (zip aberto sem extrair). Atenção para quem desenvolve: rodar um build de `bin\` com a opção ligada aponta a inicialização para ele; abra o exe de `publish\` depois para voltar.

## Eventos do sistema (`SystemEvents`)

| Evento | Reação |
|---|---|
| `DisplaySettingsChanged` | Recria os overlays (monitores mudaram) e reaplica |
| `TimeChanged` | Reconfere a agenda dia/noite |
| `PowerModeChanged` (Resume) | Reconfere a agenda ao voltar da suspensão |

Os handlers são removidos em `ExitThreadCore`.

## Publicação

```bash
dotnet publish -c Release -r win-x64 -p:SelfContained=false -p:PublishSingleFile=true -o publish
```

Gera `publish\PaperWindow.exe` (depende do .NET 10 Desktop Runtime). A pasta `publish/`, `bin/` e `obj/` ficam fora do git.

### Releases para outras pessoas

O workflow `.github/workflows/release.yml` roda quando uma tag `v*` é enviada (`git tag v1.0.0 && git push origin v1.0.0`). Ele publica o exe **self-contained** (`SelfContained=true`, `PublishSingleFile`, `EnableCompressionInSingleFile`), para quem baixa não precisar do .NET, compacta junto com o `LICENSE`, gera o SHA256 e cria o release no GitHub com as notas automáticas. A versão do assembly vem da tag (`-p:Version`).

A versão do exe vem da tag (`-p:Version`); veja [atualizacoes.md](atualizacoes.md).

O exe **não é assinado**, então o SmartScreen avisa na primeira execução (o README explica como seguir). Assinar (por exemplo pelo SignPath Foundation, que atende projetos open source) é o passo que remove ou reduz o aviso. O projeto usa a licença MIT (`LICENSE`).
