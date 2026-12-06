# Jarvis

Asistente de voz 100 % local y offline para Windows (.NET 11).

**Flujo:** micrófono → VAD Silero (sherpa-onnx) → Whisper large-v3-turbo (CUDA) → wake word "Jarvis" en el texto
→ qwen3.5:9b en Ollama (con razonamiento) y tool calling → voz Supertonic 3 (sherpa-onnx) → altavoces.

Tras cada respuesta sigue escuchando 6 s (`Jarvis:Pipeline:FollowUpWindow`), así que puedes seguir hablando sin repetir "Jarvis".

El modelo empieza cada respuesta con un emoji de tono (🔵 normal, 🟢 algo bueno, 🔴 peligroso o que no le gusta) que nunca se pronuncia:
`ToneMarker` lo detecta y el HUD cambia de color y de forma (círculo, onda suave o picos). Pedir confirmación siempre pone el tono en rojo.

## Estructura

| Proyecto | Capa | Contenido |
|---|---|---|
| `src/Jarvis.Core` | Aplicación | Contratos (`IAudioInput`, `IVoiceActivityDetector`, `ISpeechToText`, `IConversationEngine`, `ITextToSpeech`, `IAssistantTool`...) y el orquestador `VoicePipeline`. Sin motores de IA ni APIs de Windows. |
| `src/Jarvis.Infrastructure` | Infraestructura | Un adaptador por motor (NAudio, sherpa-onnx, Whisper.net, OllamaSharp) + sus `Options`. |
| `src/Jarvis.Actions` | Herramientas | Acciones que el LLM puede invocar para controlar Windows (`AssistantTool<TArgs>`), una carpeta por funcionalidad con su adaptador de Windows detrás de una interfaz. |
| `src/Jarvis.App` | Host | Composition root de consola: Generic Host, DI y `appsettings.json`. |
| `src/Jarvis.Hud` | Host | Composition root WPF con el círculo animado que reacciona a tu voz y a la de Jarvis. Usa el mismo `appsettings.json` que `Jarvis.App`. |
| `tests/Jarvis.Core.Tests` | Tests | xUnit v3 con fakes del pipeline. |
| `tests/Jarvis.Actions.Tests` | Tests | xUnit v3 de las acciones con adaptadores falsos (nunca tocan el sistema). |

Ejecuta solo uno de los dos hosts a la vez: los dos abren el micrófono y cargan los modelos en la GPU.

## Acciones

| Herramienta | Qué hace |
|---|---|
| `get_current_time` | Fecha y hora local. |
| `set_volume`, `change_volume`, `set_mute` | Volumen del dispositivo de salida por defecto. |
| `control_media` | Reproducir/pausar, siguiente, anterior y parar (teclas multimedia). |
| `open_application`, `close_application` | Abre cualquier app del menú Inicio (`shell:AppsFolder`) o cierra sus ventanas con normalidad. |
| `open_website`, `search_web` | Abre una web (solo http/https) o busca en Google o YouTube. |
| `open_folder` | Documentos, Descargas, Escritorio, Imágenes, Música, Vídeos, carpeta personal y Este equipo. |
| `lock_computer`, `power` | Bloquear, suspender, apagar o reiniciar (estas dos piden confirmación por voz) y cancelar un apagado pendiente. |

No necesita permisos de administrador. Por diseño no ejecuta comandos arbitrarios ni borra archivos.

Los modelos viven en `models/` (fuera de git) y se configuran en `Jarvis:Models:RootPath`.
Si falta algún fichero, la app falla al arrancar con un mensaje claro.

## Paquetes

Gestión centralizada en `Directory.Packages.props` (el gestor NuGet de Visual Studio lo respeta solo).
Los motores se referencian desde `Jarvis.Infrastructure`.

## Comandos

```powershell
dotnet build Jarvis.slnx
dotnet test --solution Jarvis.slnx
dotnet run --project src/Jarvis.App
dotnet run --project src/Jarvis.Hud
```
