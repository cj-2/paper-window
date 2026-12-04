# Paper Window

<img src="assets/paper-preview.png" width="96" alt="Ícone do Paper Window: um jornalzinho sorridente">

Deixa a tela do Windows com cara de e-paper / papel:

- **Filtro de cor em tela cheia** (Magnification API do Windows): tons de cinza puxados para papel quente. O preto vira cinza-tinta e o branco vira off-white, com o contraste um pouco menor, como num e-ink.
- **Textura de papel**: uma janela transparente que ignora cliques, fica sempre no topo e cobre todos os monitores com grão e fibras sutis.
- **Atalho de teclado** para ligar/desligar de qualquer lugar: `Ctrl+Alt+Win+P` (dá para trocar)
- Ícone na bandeja do sistema (perto do relógio):
  - **Duplo clique** ou **Configurações...**: abre a janela de configuração
  - **Efeito papel ativo**: liga/desliga
  - **Perfil**: troca rápida entre perfis salvos
  - **Sair**: fecha e devolve as cores normais

## Configurações

Tudo é aplicado na hora como prévia. As mudanças de perfil só são guardadas quando você clica em **Salvar**; as opções gerais são salvas ao fechar a janela. Tudo fica em `%APPDATA%\PaperWindow\settings.json`.
Na primeira execução a janela abre sozinha.

No topo ficam **Efeito ativo** e o **Perfil** que está sendo editado. Abaixo, as abas **Cor e brilho**, **Textura** e **Mouse** mexem no visual do perfil; **Dia e noite** e **Geral** valem para todos os perfis. **Importar**, **Exportar**, **Restaurar padrão** e **Fechar** ficam no rodapé.

| Onde | Opção | O que faz |
|---|---|---|
| Topo | Efeito ativo | Liga/desliga filtro e textura |
| Topo | Perfil | Escolhe o perfil ativo; **Salvar** guarda as alterações, **Novo...** cria um perfil com o visual da tela, **Renomear...** e **Excluir** |
| Cor e brilho | Efeito de cor | E-ink quente, E-ink neutro, Sépia, Jornal, Papel kraft, Papel colorido (mantém um pouco da cor) |
| Cor e brilho | Intensidade do filtro | 0% = cores originais, 100% = efeito completo |
| Cor e brilho | Filtro de luz azul | Esquenta a tela reduzindo azul (até 65%) e um pouco de verde (até 25%), como uma luz noturna; 0% = desligado |
| Cor e brilho | Brilho | Escurece a tela por software, de 100% (normal) até 20%; funciona em qualquer monitor e escurece além do mínimo do próprio monitor |
| Textura | Textura do papel | Fibras, Grão fino, Jornal (pontilhado), Aquarela |
| Textura | Opacidade da textura | 0% = sem textura, 100% = textura máxima |
| Mouse | Cursor temático | Troca a seta, a mãozinha de links e o cursor de texto por cursores desenhados nas cores do perfil. Estilos: Seta de tinta, Lápis, Caneta bico de pena, Giz de cera |
| Mouse | Tamanho do cursor | 32 px (padrão), 40 px ou 48 px para o cursor temático. Em 32 px o contorno fica um pouco serrilhado nas pontas; os tamanhos maiores ficam mais lisos. Com a escala do Windows acima de 100% ou o ponteiro do sistema maior, cresce na mesma proporção |
| Mouse | Rastro de tinta ao arrastar | Enquanto o botão principal está pressionado, o mouse deixa um traço de tinta que vai afinando e desbotando, como caneta no papel ou o "fantasma" de telas e-ink. A duração vai de 0,2 s a 1,5 s |
| Mouse | Espessura do rastro | Grossura do traço com o botão pressionado, de 2 px a 12 px. Ao soltar, o traço afina até 30% disso |
| Mouse | Pingo de tinta ao clicar | Cada clique deixa um pingo de tinta que se espalha numa manchinha com respingos e some em menos de 1 s. Liga/desliga separado do rastro |
| Dia e noite | Trocar de perfil automaticamente entre dia e noite | Ativa o perfil do dia e o da noite nos horários escolhidos (veja [Dia e noite](#dia-e-noite)) |
| Dia e noite | Tema do Windows: Escuro | Liga/desliga o modo escuro do Windows na hora (apps e sistema). Também no menu da bandeja, em **Tema escuro do Windows** |
| Dia e noite | Mudar o tema do Windows: claro de dia, escuro à noite | Usa os mesmos horários para alternar o modo claro/escuro do Windows (apps e sistema). Funciona com ou sem a troca de perfil |
| Dia e noite | Trocar o esquema de cores do Windows Terminal junto com o tema do Windows | Faz o Windows Terminal usar um esquema claro quando o Windows está no modo claro e um escuro no modo escuro. Desligada por padrão. Escolha os esquemas em **Terminal de dia** (padrão Tango Light) e **Terminal à noite** (padrão Tango Dark) |
| Geral | Esconder a textura em prints, gravações e compartilhamento de tela | A textura continua visível para você, mas não aparece em prints, gravações nem compartilhamento de tela (Windows 10 2004+). Ligada por padrão |
| Geral | Esconder rastro e pingos de tinta em prints, gravações e compartilhamento | O mesmo para o rastro e os pingos de tinta. Ligada por padrão; desligue se quiser que apareçam na gravação para mostrar onde você aponta e clica. O filtro de cor depende da ferramenta: a Ferramenta de Captura do Windows (Win+Shift+S) não o inclui, mas gravadores de tela que capturam pelo método clássico sim |
| Geral | Atalho liga/desliga | Atalho global para ligar/desligar o efeito |
| Geral | Avisar quando houver versão nova | Consulta o GitHub no máximo uma vez por dia e mostra um balão na bandeja quando há versão nova. Ligada por padrão. **Verificar agora** checa na hora e a versão do programa aparece ao lado |
| Geral | Iniciar com o Windows | Abre sozinho ao fazer login (`HKCU\...\Run`). Vem ligada na primeira vez que o programa abre (desde que o exe não esteja dentro de um zip); depois é só desmarcar |

### Perfis

Cada perfil guarda um visual: efeito de cor, intensidade, luz azul, brilho, textura, opacidade e os efeitos do mouse (cursor temático, rastro de tinta e pingo de tinta, cada um com o seu liga/desliga).
Mexer nesses controles mostra o resultado na tela na hora, mas só altera o perfil quando você clica em **Salvar**. O botão fica ativo só quando há alterações.

- Se você trocar de perfil, importar, exportar, fechar a janela ou sair do programa com alterações pendentes, ele pergunta se quer salvar (**Sim**/**Não**/**Cancelar**). **Não** descarta as alterações e volta o visual salvo.
- **Novo...** funciona como "salvar como": cria um perfil com o visual que está na tela e deixa o perfil original como estava salvo.
- **Restaurar padrão** volta os controles para os valores padrão. Clique em **Salvar** para manter.
As opções gerais (efeito ativo, dia e noite, esconder em prints, atalho, iniciar com o Windows) valem para todos os perfis.

Arquivos de configuração antigos (de antes dos perfis) viram automaticamente um perfil chamado "Padrão".

### Dia e noite

Com **Trocar de perfil automaticamente entre dia e noite** marcado, o programa ativa o **Perfil do dia** a partir do horário do dia e o **Perfil da noite** a partir do horário da noite. A noite pode passar da meia-noite (ex.: 19:00 até 07:00).

- A troca acontece ao abrir o programa, na virada de cada período (conferida a cada 30 s), ao voltar da suspensão e quando o relógio do Windows muda.
- Um perfil escolhido à mão (no menu ou na janela) vale até a próxima virada de período.
- Mudar o agendamento (ligar, trocar o perfil ou o horário) aplica o perfil do período atual na hora.
- Se houver alterações não salvas no perfil ativo, a troca espera até você salvar ou descartar.
- Excluir um perfil usado no agendamento faz o horário apontar para o primeiro perfil; renomear acompanha o novo nome.
- No menu da bandeja, **Perfil** mostra qual período e perfil estão agendados agora.

Com **Mudar o tema do Windows: claro de dia, escuro à noite** marcado, o programa põe o Windows no modo claro no horário do dia e no modo escuro no horário da noite (o mesmo que Configurações > Personalização > Cores, para apps e sistema). Funciona sozinho, sem precisar da troca de perfil, e segue as mesmas regras de quando acontece. Ao abrir o programa, o tema só é ajustado depois de 30 s, para dar tempo de o Windows terminar de carregar o tema ao iniciar. Um modo escolhido à mão nas Configurações do Windows vale até a próxima virada de período. Desligar a opção deixa o Windows no modo em que estiver.

Com **Trocar o esquema de cores do Windows Terminal junto com o tema do Windows** marcado, o programa configura o Windows Terminal para seguir o modo claro/escuro do Windows, usando os esquemas escolhidos para o dia e para a noite. O terminal troca de esquema sempre que o modo do Windows muda; para isso acontecer nos horários, ligue também **Mudar o tema do Windows**. O programa edita o `settings.json` do Windows Terminal (guarda uma cópia em `settings.json.bak-paperwindow`); desligar a opção não desfaz o que já foi gravado. Perfis do terminal com esquema de cores próprio não são alterados.

### Atalho de teclado

O padrão é `Ctrl+Alt+Win+P`. Para trocar (por exemplo, se conflitar com outro atalho seu):

1. Clique no campo **Atalho liga/desliga**
2. Pressione a nova combinação. Ela precisa ter Ctrl, Alt ou Win, ou ser uma tecla F1–F24 sozinha
3. **Delete** ou **Backspace** deixa sem atalho, e **Esc** cancela

Se outro programa já usa a combinação, aparece um aviso em vermelho na janela (e um balão na bandeja ao iniciar). Aí é só escolher outra.

### Importar e exportar

- **Exportar...** salva todos os perfis e as opções gerais num arquivo `.json`, para backup, para levar para outro PC ou para compartilhar.
- **Importar...** **adiciona** os perfis do arquivo aos seus, sem apagar nada: perfis idênticos são ignorados, e nomes repetidos ganham um sufixo, como "Noite (2)". O perfil que estava ativo no arquivo passa a ser o ativo. As suas opções gerais não mudam.
- Efeitos ou texturas que não existem nesta versão voltam para o padrão, e valores fora da faixa são ajustados para 0–100%.
- "Iniciar com o Windows" não entra no arquivo, porque é uma configuração de cada computador.

## Instalar

1. Baixe o `PaperWindow-vX.Y.Z-win-x64.zip` mais recente em [Releases](../../releases) e extraia. Não precisa instalar o .NET.
2. Rode o `PaperWindow.exe`. A janela de configurações abre sozinha na primeira vez.

**Aviso do Windows:** o programa ainda não é assinado digitalmente, então o SmartScreen pode mostrar "O Windows protegeu o computador". Clique em **Mais informações** e depois em **Executar assim mesmo**. O código-fonte é todo deste repositório.

Para conferir que o arquivo não foi alterado, compare o hash com o do arquivo `.sha256` do release:

```powershell
(Get-FileHash .\PaperWindow-vX.Y.Z-win-x64.zip -Algorithm SHA256).Hash
```

**Atualizando:** o programa avisa com um balão na bandeja quando existe uma versão nova no GitHub (ele só avisa, não instala). Clique no balão para abrir a página, baixe o zip e abra o novo `PaperWindow.exe`: ele fecha sozinho a versão que estava aberta e assume o lugar dela (se quiser, apague o exe antigo depois). Se **Iniciar com o Windows** estiver ligado, o programa corrige sozinho o caminho para a nova pasta; suas configurações ficam em `%APPDATA%\PaperWindow` e continuam valendo. Para checar na hora, use **Verificar atualizações...** no menu da bandeja. A versão aparece na aba **Geral**.

**Privacidade do aviso:** a verificação consulta `api.github.com` no máximo uma vez por dia e não envia nenhum dado seu (só o nome e a versão do programa). Dá para desligar em **Geral → Avisar quando houver versão nova**.

**Desinstalar:** desmarque **Iniciar com o Windows** nas configurações, saia pela bandeja (**Sair**, que devolve cores e cursores) e apague o `PaperWindow.exe`. As configurações ficam em `%APPDATA%\PaperWindow` e podem ser apagadas também.

## Compilar

Requer o .NET 10 SDK.

```bash
dotnet publish -c Release -r win-x64 -p:SelfContained=false -p:PublishSingleFile=true -o publish
```

O executável sai em `publish\PaperWindow.exe` (precisa do .NET 10 Desktop Runtime instalado).
Se quiser um exe que roda em qualquer PC sem runtime, troque por `-p:SelfContained=true` (fica com ~70 MB comprimido).

## Testes

```bash
dotnet test tests/PaperWindow.Tests
```

A suíte (xUnit) cobre as regras de configuração, perfis, agenda, atalho, cores, textura, tinta e cursores, sem mexer no seu Windows. O projeto é desenvolvido com TDD; veja [docs/testes.md](docs/testes.md).

## Ajustes

- Novos efeitos de cor: adicione uma linha em `ColorEffects.All` (`ColorEffects.cs`) com cor da tinta, cor do papel e quanto da cor original manter
- Novas texturas: adicione uma linha em `TextureStyles.All` (`PaperTexture.cs`) com o peso de cada camada de ruído e a cor do grão
- Opacidade máxima da textura: `MaxAlpha` em `PaperTexture.cs`
- Ícone (jornalzinho): desenhado por código em `tools\make-icon.ps1`; edite e rode `pwsh tools\make-icon.ps1` para gerar `assets\paper.ico` de novo

## Limitações

- O Windows desenha o cursor numa camada própria, fora do filtro de cor; por isso, sem o "Cursor temático", ele fica com as cores originais. O cursor temático recebe as cores já convertidas pelo perfil.
- O cursor temático troca a seta, a mãozinha e o cursor de texto; os outros (redimensionar, carregando etc.) continuam os do sistema. Os originais voltam ao desligar a opção, desligar o efeito ou sair do programa (e também ao reiniciar ou fazer logoff, caso o programa feche de forma inesperada).
- O brilho por software escurece as cores, mas não a luz de fundo do monitor: não economiza energia, e o preto fica um pouco menos profundo do que baixando o brilho no próprio monitor.
- O filtro de luz azul soma com a "Luz noturna" do Windows se as duas estiverem ligadas; normalmente vale usar só uma.
- O filtro de cor pode ou não aparecer em prints, dependendo da ferramenta de captura usada; as opções de esconder valem só para a textura e para o rastro e os pingos.
- O cursor temático sempre aparece em prints e gravações, porque substitui o próprio cursor do Windows.
- Arquivos de configuração de antes da divisão das opções de esconder aplicam o valor antigo às duas.
- O Windows só permite um filtro de cor da Magnification por vez: se você usar Lupa/inversão de cores ao mesmo tempo, um sobrescreve o outro.
