# NestPack

> Este README é uma tradução automática do inglês apenas para referência; se algo não estiver claro, os READMEs em chinês e inglês prevalecem.

**Incorpore uma pasta inteira de aplicativo em um único EXE.** Interface real do WinUI 3, 33 idiomas de interface, AGPL-3.0-ou-posterior, aviso de segurança e responsabilidade incorporado.

NestPack é um empacotador de arquivo único para Windows x64 no Windows 10/11. Escolha uma pasta que contenha o programa principal (um lançador ou o próprio aplicativo), e o NestPack comprime toda a árvore de diretórios — EXE principal, DLLs, plugins, recursos e pastas vazias — em um único `.exe` contendo o ícone e as informações de versão que você escolher.

> **Real WinUI 3**: a interface usa controles nativos do Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, seletores nativos), não controles WPF ou desenhados à mão.

## Recursos

- **Aplicativo de desktop Real WinUI 3**: SDK de aplicativo do Windows autônomo, plano de fundo Mica no Windows 11 (substituição sólida no Windows 10), barra de título nativa, segue o tema claro/escuro do sistema.
- **Uma pasta para um EXE**: preserva a estrutura de diretórios e pastas vazias; reúne o programa principal, DLLs dependentes, plugins e recursos.
- **Preparado uma vez, depois lançado diretamente**: o launcher nativo `C++` extrai o payload para `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` na primeira execução; lançamentos posteriores iniciam o programa principal a partir desse cache sem extrair ou re-verificar.
- **Escolha qualquer programa principal**: quando uma pasta contém vários arquivos `.exe`, escolha qual deve iniciar.
- **Informações do ícone e da versão**: extrai o ícone do programa principal por padrão, aceita um `.ico` personalizado e grava o nome do aplicativo e a versão nos recursos do executável gerado.
- **33 idiomas de interface**: Inglês, Chinês Simplificado, Chinês Tradicional, Japonês, Coreano, Espanhol, Francês, Alemão, Italiano, Português (Brasil/Portugal), Russo, Ucraniano, Polonês, Holandês, Sueco, Dinamarquês, Norueguês Bokmål, Finlandês, Tcheco, Eslovaco, Húngaro, Romeno, Búlgaro, Grego, Turco, Árabe, Hebraico, Hindi, Indonésio, Malaio, Tailandês e Vietnamita. Segue o idioma de exibição do Windows por padrão e pode ser alterado em Sobre → Idioma da interface; o Árabe muda para RTL.
- **Gerenciamento de cache**: inspecione, abra, exclua ou limpe caches de aplicativos preparados sem tocar nos EXEs gerados.
- **Linha de comando**: o mesmo `NestPack.exe` também empacota a partir da CLI para uso em CI.
- **Ícone SVG feito à mão**: `assets/icon.svg` é um ícone vetorial desenhado à mão (sem geração de imagem por IA); arquivos PNG/ICO são renderizados localmente a partir dele.
- **Aviso de segurança e responsabilidade**: mostrado na página Pack e em Sobre → Segurança & responsabilidade em 33 idiomas.

## Como funciona

1. **Pacote**: O NestPack verifica a pasta, constrói um manifesto (caminho, tamanho, CRC32, SHA-256), comprime cada arquivo com Deflate puro, adiciona o payload ao stub nativo e modifica os recursos de ícone e versão.
2. **Primeira inicialização**: o stub verifica e extrai o payload para `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, então grava de forma atômica um marcador `.ready`. Inicializações concorrentes compartilham um mutex e não extraem duas vezes.
3. **Inicializações posteriores**: quando `.ready` existe, o stub inicia o programa principal diretamente do diretório de cache — sem extração e sem verificação repetida.

## Limites

- Somente Windows 10/11 x64; alvos de 32 bits e ARM64 não são suportados.
- Limite de arquivo único: 2 GB; links simbólicos e junções de diretório são ignorados.
- EXEs gerados não são assinados por padrão e podem acionar o Windows SmartScreen; assine-os com seu próprio certificado para lançamentos públicos.
- A máquina de destino deve fornecer dependências de tempo de execução externas, como WebView2 Runtime ou o runtime do VC, quando o aplicativo empacotado precisar delas.
- Pastas de cache antigas permanecem até serem removidas na página de Cache ou excluídas manualmente.

## Construir

Requisitos: .NET SDK 10, os pacotes NuGet `Microsoft.WindowsAppSDK` 2.7.2 e `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, e opcionalmente MinGW-w64 para reconstruir o inicializador `C++` a partir do código-fonte.

Execute o script de construção de uma etapa `pwsh -File build.ps1`; ele restaura os ativos binários a partir de suas cópias em texto `.b64`, recompila o stub nativo quando o MinGW estiver disponível e executa `dotnet build` para a interface WinUI 3. Para construir apenas a interface, execute `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. O repositório armazena apenas arquivos de texto; ativos binários como `app.ico`, `app-icon.png` e `stub.exe` são restaurados automaticamente no momento da construção.

Uso do CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Segurança e aviso

O NestPack apenas comprime e empacota os arquivos que você escolhe. Ele não escaneia, revisa ou endossa o que você empacota, e você é totalmente responsável pelos programas que cria e distribui. Empacote apenas softwares em que confia, cumpra as leis aplicáveis e escaneie e assine suas versões antes da distribuição. EXEs gerados não são assinados por padrão.

Leia os termos completos em chinês e inglês em [DISCLAIMER.md](../../DISCLAIMER.md). Uma tradução localizada é fornecida em [DISCLAIMER.pt-BR.md](DISCLAIMER.pt-BR.md).

## Licença

O NestPack é lançado sob a **Licença Pública Geral Affero GNU v3.0 ou posterior (AGPL-3.0-ou-posterior)**; veja [LICENSE](../../LICENSE). Componentes de terceiros: o lançador incorpora miniz (MIT); a interface utiliza Windows App SDK / WinUI 3 (MIT).

## Links

- Documentação em chinês: [README.md](../../README.md)
- Documentação em inglês: [README.en.md](../../README.en.md)
- Segurança e aviso: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licença: [LICENSE](../../LICENSE)

