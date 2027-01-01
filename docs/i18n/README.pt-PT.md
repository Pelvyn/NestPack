# NestPack

> Este README é uma tradução automática do inglês apenas para referência; se algo não estiver claro, os READMEs em chinês e inglês prevalecem.

**Incorpore uma pasta de aplicação inteira num único EXE.** Interface real WinUI 3, 33 idiomas de interface, AGPL-3.0-ou-posterior, aviso de segurança e responsabilidade incorporado.

NestPack é um empacotador de ficheiros único para Windows x64 para Windows 10/11. Escolha uma pasta que contenha o programa principal (um lançador ou a própria aplicação), e o NestPack comprime toda a árvore de diretórios — EXE principal, DLLs, plugins, recursos e pastas vazias — num único `.exe` autónomo com o ícone e a informação de versão que escolher.

> **Real WinUI 3**: a interface utiliza controlos nativos do Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, seletores nativos), não WPF ou controlos desenhados à mão.

## Funcionalidades

- **Aplicação de ambiente de trabalho Real WinUI 3**: App SDK do Windows autónomo, fundo Mica no Windows 11 (substituição sólida no Windows 10), barra de título nativa, segue o tema claro/escuro do sistema.
- **Uma pasta para um EXE**: preserva a estrutura de diretórios e pastas vazias; reúne o programa principal, DLLs dependentes, plugins e recursos.
- **Preparado uma vez, depois lançado diretamente**: o lançador nativo `C++` extrai a carga útil para `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` na primeira execução; lançamentos posteriores iniciam o programa principal a partir desse cache sem extrair ou verificar novamente.
- **Escolha qualquer programa principal**: quando uma pasta contém vários ficheiros `.exe`, escolha qual deles deve iniciar.
- **Informações do ícone e da versão**: extrai o ícone do programa principal por defeito, aceita um `.ico` personalizado, e escreve o nome da aplicação e a versão nos recursos do executável gerado.
- **33 idiomas de interface**: Inglês, Chinês Simplificado, Chinês Tradicional, Japonês, Coreano, Espanhol, Francês, Alemão, Italiano, Português (Brasil/Portugal), Russo, Ucraniano, Polaco, Neerlandês, Sueco, Dinamarquês, Norueguês Bokmål, Finlandês, Checo, Eslovaco, Húngaro, Romeno, Búlgaro, Grego, Turco, Árabe, Hebraico, Hindi, Indonésio, Malaio, Tailandês e Vietnamita. Segue o idioma de exibição do Windows por defeito e pode ser alterado em Sobre → Idioma da interface; o Árabe muda para RTL.
- **Gestão de cache**: inspecionar, abrir, eliminar ou limpar caches de aplicações preparados sem mexer nos EXEs gerados.
- **Linha de comando**: o mesmo `NestPack.exe` também faz a embalagem a partir da CLI para uso em CI.
- **Ícone SVG desenhado à mão**: `assets/icon.svg` é um ícone vetorial desenhado à mão (sem geração de imagem por IA); ficheiros PNG/ICO são gerados localmente a partir dele.
- **Aviso de segurança e responsabilidade**: exibido na página Pack e em Sobre → Segurança & responsabilidade em 33 idiomas.

## Como funciona

1. **Pacote**: O NestPack verifica a pasta, constrói um manifesto (caminho, tamanho, CRC32, SHA-256), comprime cada ficheiro com Deflate puro, adiciona a carga útil ao stub nativo e modifica os recursos de ícone e versão.
2. **Primeira execução**: o stub verifica e extrai a carga útil para `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, depois escreve de forma atómica um marcador `.ready`. As execuções simultâneas partilham um mutex e não extraem duas vezes.
3. **Execuções posteriores**: quando `.ready` existe, o stub inicia o programa principal diretamente a partir da pasta de cache — sem extração nem verificação repetida.

## Limites

- Apenas Windows 10/11 x64; as versões de 32 bits e ARM64 não são suportadas.
- Limite por ficheiro: 2 GB; ligações simbólicas e junções de diretório são ignoradas.
- Os EXEs gerados não são assinados por padrão e podem ativar o Windows SmartScreen; assine-os com o seu próprio certificado para lançamentos públicos.
- A máquina de destino deve fornecer dependências de tempo de execução externas, como o WebView2 Runtime ou o runtime VC, quando a aplicação empacotada delas precisar.
- As pastas de cache antigas permanecem até serem removidas da página de Cache ou eliminadas manualmente.

## Construir

Requisitos: .NET SDK 10, os pacotes NuGet `Microsoft.WindowsAppSDK` 2.7.2 e `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, e opcionalmente MinGW-w64 para reconstruir o lançador `C++` a partir do código-fonte.

Execute o script de construção de um passo `pwsh -File build.ps1`; ele restaura os ativos binários a partir das suas cópias em texto `.b64`, recompila o stub nativo quando o MinGW está disponível, e executa `dotnet build` para a interface WinUI 3. Para construir apenas a interface, execute `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. O repositório armazena apenas ficheiros de texto; os ativos binários, como `app.ico`, `app-icon.png` e `stub.exe`, são restaurados automaticamente durante a construção.

Uso da CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Segurança e aviso

O NestPack apenas comprime e empacota os ficheiros que escolher. Não analisa, revê, nem endossa o que empacota, e você é totalmente responsável pelos programas que cria e distribui. Apenas empacote software em que confia, cumpra as leis aplicáveis, e analise e assine as suas versões antes da distribuição. Os EXEs gerados não são assinados por padrão.

Leia os termos completos em chinês e inglês em [DISCLAIMER.md](../../DISCLAIMER.md). Uma tradução localizada é fornecida em [DISCLAIMER.pt-PT.md](DISCLAIMER.pt-PT.md).

## Licença

O NestPack é lançado sob a **Licença Pública Geral Aferro GNU v3.0 ou posterior (AGPL-3.0-or-later)**; ver [LICENSE](../../LICENSE). Componentes de terceiros: o launcher incorpora o miniz (MIT); a interface utiliza o Windows App SDK / WinUI 3 (MIT).

## Links

- Documentação chinesa: [README.md](../../README.md)
- Documentação em inglês: [README.en.md](../../README.en.md)
- Segurança e aviso: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licença: [LICENSE](../../LICENSE)

