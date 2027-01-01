# NestPack

> Este README es una traducción automática del inglés solo para referencia; si algo no está claro, prevalecen los READMEs en chino e inglés.

**Anida toda una carpeta de la aplicación en un solo EXE.** Interfaz real de WinUI 3, 33 idiomas de interfaz, AGPL-3.0-o-posterior, aviso de seguridad y responsabilidad incorporado.

NestPack es un empaquetador de un solo archivo para Windows x64 compatible con Windows 10/11. Elige una carpeta que contenga el programa principal (un lanzador o la propia aplicación), y NestPack comprime todo el árbol de directorios — EXE principal, DLLs, complementos, recursos y carpetas vacías — en un único `.exe` independiente que lleva el icono y la información de versión que elijas.

> **Real WinUI 3**: la interfaz utiliza controles nativos del Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, selectores nativos), no controles WPF ni dibujados a mano.

## Características

- **Aplicación de escritorio Real WinUI 3**: SDK de aplicaciones de Windows autónomo, fondo Mica en Windows 11 (sólido como alternativa en Windows 10), barra de título nativa, sigue el tema claro/oscuro del sistema.
- **Una carpeta para un EXE**: conserva la estructura de directorios y carpetas vacías; reúne el programa principal, DLLs dependientes, complementos y recursos.
- **Preparado una vez, luego se lanza directamente**: el lanzador nativo `C++` extrae la carga útil a `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` en la primera ejecución; los lanzamientos posteriores inician el programa principal desde esa caché sin extraer ni verificar nuevamente.
- **Elige cualquier programa principal**: cuando una carpeta contiene varios archivos `.exe`, elige cuál debería iniciarse.
- **Información de icono y versión**: extrae el icono del programa principal por defecto, acepta un `.ico` personalizado y escribe el nombre de la aplicación y la versión en los recursos del ejecutable generado.
- **33 idiomas de interfaz**: inglés, chino simplificado, chino tradicional, japonés, coreano, español, francés, alemán, italiano, portugués (Brasil/Portugal), ruso, ucraniano, polaco, neerlandés, sueco, danés, noruego bokmål, finlandés, checo, eslovaco, húngaro, rumano, búlgaro, griego, turco, árabe, hebreo, hindi, indonesio, malayo, tailandés y vietnamita. Por defecto sigue el idioma de visualización de Windows y se puede cambiar en Acerca de → Idioma de la interfaz; el árabe cambia a RTL.
- **Gestión de caché**: inspeccionar, abrir, eliminar o limpiar cachés de aplicaciones preparadas sin tocar los EXE generados.
- **Línea de comandos**: el mismo `NestPack.exe` también empaqueta desde la CLI para uso en CI.
- **Icono SVG dibujado a mano**: `assets/icon.svg` es un icono vectorial dibujado a mano (sin generación de imágenes por IA); los archivos PNG/ICO se generan localmente a partir de él.
- **Aviso de seguridad y responsabilidad**: mostrado en la página de Empaquetar y en Acerca de → Seguridad y responsabilidad en 33 idiomas.

## Cómo funciona

1. **Empaquetado**: NestPack escanea la carpeta, construye un manifiesto (ruta, tamaño, CRC32, SHA-256), comprime cada archivo con Deflate sin formato, agrega la carga útil al stub nativo y modifica el icono y los recursos de versión.
2. **Primer lanzamiento**: el stub verifica y extrae la carga útil en `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, luego escribe de manera atómica un marcador `.ready`. Los lanzamientos concurrentes comparten un mutex y no extraen dos veces.
3. **Lanzamientos posteriores**: cuando `.ready` existe, el stub inicia el programa principal directamente desde el directorio de caché — sin extracción y sin verificación repetida.

## Límites

- Solo Windows 10/11 x64; no se admiten los objetivos de 32 bits y ARM64.
- Límite de archivo único: 2 GB; se omiten los enlaces simbólicos y los puntos de unión de directorio.
- Los EXE generados no están firmados por defecto y pueden activar Windows SmartScreen; fírmelos con su propio certificado para lanzamientos públicos.
- La máquina de destino debe proporcionar dependencias externas de tiempo de ejecución como WebView2 Runtime o el runtime de VC cuando la aplicación empaquetada las necesite.
- Las carpetas de caché antiguas permanecen hasta que se eliminen desde la página de Caché o manualmente.

## Construir

Requisitos: .NET SDK 10, los paquetes NuGet `Microsoft.WindowsAppSDK` 2.7.2 y `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, y opcionalmente MinGW-w64 para reconstruir el lanzador `C++` desde el código fuente.

Ejecute el script de compilación de un solo paso `pwsh -File build.ps1`; restaura los activos binarios desde sus copias en texto `.b64`, recompila el stub nativo cuando MinGW está disponible y ejecuta `dotnet build` para la interfaz WinUI 3. Para compilar solo la UI, ejecute `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. El repositorio almacena únicamente archivos de texto; los activos binarios como `app.ico`, `app-icon.png` y `stub.exe` se restauran automáticamente en tiempo de compilación.

Uso de CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Seguridad y descargo de responsabilidad

NestPack solo comprime y empaqueta los archivos que elijas. No escanea, revisa ni respalda lo que empaquetas, y eres totalmente responsable de los programas que construyas y distribuyas. Empaqueta únicamente software en el que confíes, cumple con las leyes aplicables y escanea y firma tus compilaciones antes de distribuirlas. Los archivos EXE generados no están firmados por defecto.

Lea los términos completos en chino e inglés en [DISCLAIMER.md](../../DISCLAIMER.md). Una traducción localizada se proporciona en [DISCLAIMER.es.md](DISCLAIMER.es.md).

## Licencia

NestPack se publica bajo la **Licencia Pública General Affero de GNU v3.0 o posterior (AGPL-3.0-o-posterior)**; ver [LICENSE](../../LICENSE). Componentes de terceros: el lanzador incorpora miniz (MIT); la interfaz utiliza Windows App SDK / WinUI 3 (MIT).

## Enlaces

- Documentación en chino: [README.md](../../README.md)
- Documentación en inglés: [README.en.md](../../README.en.md)
- Seguridad y descargo de responsabilidad: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licencia: [LICENSE](../../LICENSE)

