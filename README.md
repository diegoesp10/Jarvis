# Jarvis

Asistente de voz 100 % local y offline para Windows (.NET 11).

**Flujo:** micrófono → VAD Silero (sherpa-onnx) → Whisper large-v3-turbo (CUDA) → wake word "Jarvis" en el texto
→ gemma4:12b en Ollama (con razonamiento) y tool calling → voz Supertonic 3 (sherpa-onnx) → altavoces.

Whisper decodifica con beam search (`Jarvis:Whisper:BeamSize`, 5; 1 vuelve al modo voraz): con frases de prueba baja los
errores del 12,5 % al 10,5 % por unos 30 ms más por frase. La palabra de activación admite cómo suele escribir Whisper
"Jarvis" en español (Yarvis, Harvis, Carvis, Carviz, Garvis...), pero no nombres parecidos como Javier, Travis o Carlos.

Supertonic 3 trae 10 voces en el mismo modelo: de la 0 a la 4 de mujer y de la 5 a la 9 de hombre. Se elige con
`Jarvis:TextToSpeech:SpeakerId` (ahora la 3). Supertonic lee bien los enteros y los años, pero no los decimales, las horas
ni las unidades, así que antes de hablar `SpanishNumbers` los pasa a palabras: "12,5 GB" → "doce coma cinco gigas",
"20:31" → "veinte y treinta y uno", "54 °C" → "cincuenta y cuatro grados", "37 %" → "treinta y siete por ciento".

Tras cada respuesta sigue escuchando 6 s (`Jarvis:Pipeline:FollowUpWindow`), así que puedes seguir hablando sin repetir "Jarvis".
Si se lía, di "Jarvis, empieza de cero" (o "olvida lo que hemos hablado"): borra la conversación sin pasar por el LLM y
contesta `Jarvis:Pipeline:FreshStartReply`.

**Tu voz manda.** El micrófono no se cierra mientras Jarvis habla: en cuanto hablas tú, se calla (`Jarvis:Pipeline:BargeIn`).
Di "Jarvis, aprende mi voz" y repite las ocho frases que te pide (si una sale cortada, muy baja o saturada, te la vuelve a
pedir). Guarda varias muestras de tu voz (modelo CAM++ de sherpa-onnx) en `%LOCALAPPDATA%\Jarvis\voiceprint.json`, fuera
del repositorio, descarta las frases que no suenan como las demás y calibra un umbral propio para tu voz entre
`Jarvis:Speaker:MinThreshold` (0,35) y `Jarvis:Speaker:Threshold` (0,5). Desde entonces solo te obedece a ti, te
interrumpe solo tu voz y las demás se ignoran. Cada vez que te reconoce con mucha seguridad guarda esa muestra para
adaptarse a ti con el tiempo (`Jarvis:Speaker:MaxAdaptedSamples`, 20; 0 lo desactiva). "Jarvis, aprende mejor mi voz"
añade frases nuevas sin borrar las anteriores. Juzga cada frase por su trozo más claro, así que una voz de fondo pesa menos.
Sin huella, solo se calla si le dices algo con "Jarvis" o "para", "cállate", "basta"... Esas frases cortan la respuesta sin
pasar por el LLM. El registro muestra la similitud de cada voz que rechaza.

**Con música.** El micrófono se abre en el modo comunicaciones de Windows (`Jarvis:Audio:VoiceProcessing`), que quita del
micrófono lo que suena por los altavoces del PC (música, vídeos y la propia voz de Jarvis) y reduce el ruido: en este PC baja
la música unos 46 dB. Además, desde que oye "Jarvis" hasta que termina la conversación baja el resto de apps al 30 %
(`Jarvis:Audio:DuckOthersTo`, 100 lo desactiva) y luego les devuelve su volumen; si Jarvis se cierra de golpe, lo restaura
al arrancar. La música de otro aparato (un móvil, la tele) no se puede cancelar. Si cambias `VoiceProcessing`, tu voz se
tiene que aprender de nuevo, porque el micrófono suena distinto: hasta entonces obedece a cualquiera.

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
| `tools/Jarvis.Evaluation` | Herramienta | Composition root de consola que mide al modelo con frases reales (ver "Medir al modelo"). |
| `tests/Jarvis.Core.Tests` | Tests | xUnit v3 con fakes del pipeline. |
| `tests/Jarvis.Actions.Tests` | Tests | xUnit v3 de las acciones con adaptadores falsos (nunca tocan el sistema). |
| `tests/Jarvis.Evaluation.Tests` | Tests | xUnit v3 de la puntuación y de que los casos de evaluación coinciden con las herramientas reales. |

Ejecuta solo uno de los dos hosts a la vez: los dos abren el micrófono y cargan los modelos en la GPU.

No hace falta abrir Ollama a mano: si no responde en `Jarvis:Ollama:Endpoint`, Jarvis lanza `ollama.exe serve` oculto
(lo busca en `%LOCALAPPDATA%\Programs\Ollama`, Archivos de programa o el PATH, o en `Jarvis:Ollama:ExecutablePath`) y espera a
que responda (`Jarvis:Ollama:StartupTimeout`, 30 s). Lo comprueba al arrancar y antes de cada petición.

Si un turno falla, Jarvis no se queda callado: lo dice en voz alta (`Jarvis:Pipeline:FailureMessage`, o el motivo concreto
si no consigue arrancar Ollama), el anillo se pone rojo y el HUD muestra el problema hasta tu siguiente petición.

En Visual Studio, el perfil **Jarvis.Hud (log console)** abre junto al HUD una consola con el registro en directo: lo que oye
("Heard: ..."), lo que pide y responde, las herramientas que usa, la similitud de tu voz y los errores. Cerrar esa consola cierra
Jarvis. El perfil **Jarvis.Hud** arranca sin consola.

## Acciones

| Herramienta | Qué hace |
|---|---|
| `get_current_time` | Fecha y hora local. |
| `set_volume`, `change_volume`, `set_mute` | Volumen del dispositivo de salida por defecto. |
| `control_media` | Reproducir/pausar, siguiente, anterior y parar (teclas multimedia). |
| `open_application`, `close_application` | Abre cualquier app del menú Inicio (`shell:AppsFolder`) o cierra sus ventanas con normalidad. |
| `open_website`, `search_web` | Abre una web (solo http/https) o busca en Google o YouTube. |
| `open_folder` | Documentos, Descargas, Escritorio, Imágenes, Música, Vídeos, carpeta personal y Este equipo. |
| `lock_computer`, `power` | Bloquear, suspender, apagar o reiniciar y cancelar un apagado pendiente. Apagar y reiniciar piden confirmación por voz y, si hay apps con cambios sin guardar, un instalador o Windows Update en marcha, te recomiendan esperar. |
| `learn_owner_voice` | Aprende tu voz con ocho frases para reconocerte como el dueño, o añade frases a la que ya conoce. |
| `software_updates` | Lista las actualizaciones de apps (winget), las instala en una ventana visible tras confirmar por voz, o abre Windows Update y busca actualizaciones. |
| `play_media` | Pone canciones, artistas o listas en Spotify (busca y pulsa reproducir) o en YouTube (abre directamente el primer vídeo o lista). |
| `list_open_windows`, `read_app` | Lista las ventanas abiertas y lee cualquier app o web (UI Automation con FlaUI): botones, enlaces, campos y textos numerados. |
| `click_element`, `type_text`, `press_keys`, `scroll` | Maneja la app leída con esos números: clic, doble clic, escribir, atajos de teclado y desplazarse. |
| `look_at_screen` | Hace una captura de la app o de la pantalla y se la enseña al modelo (visión) para responder lo que preguntes. |
| `get_computer_info` | Lee el PC en directo: procesador y su carga, memoria, discos, gráfica (con `nvidia-smi`: uso, memoria y temperatura), red, batería, los programas que más consumen, versión de Windows y tiempo encendido. |
| `find_files`, `open_file` | Busca archivos o carpetas por nombre en Escritorio, Documentos, Descargas, Imágenes, Música, Vídeos y OneDrive, y los abre con su app. Antes de ejecutar un programa pregunta. |
| `read_file` | Lee un documento (texto, Word, CSV, JSON, código...; los primeros 6000 caracteres) o mira una foto (JPG, PNG, BMP, GIF, TIFF) con la visión del modelo y responde lo que preguntes: qué sale, cuántas personas hay, qué pone. |
| `delete_file` | Manda un archivo o carpeta a la papelera tras confirmar por voz. Nunca borra para siempre. |
| `open_settings` | Abre una página de Configuración de Windows (pantalla, sonido, Bluetooth, Wi-Fi, apps, inicio, energía, almacenamiento, Windows Update...). |
| `clipboard` | Lee lo que has copiado o copia un texto para que lo pegues. |

**Permisos al manejar apps.** Pide confirmación por voz (y solo vale tu voz) antes de pulsar botones sensibles (enviar,
comprar, pagar, eliminar, publicar, transferir...) y antes de enviar con Intro cualquier cosa que no sea una búsqueda.
Nunca escribe en campos de contraseña. Las apps de `Jarvis:Desktop:ProtectedApps` no se leen, ni se capturan ni se manejan.
El contenido de la pantalla se le pasa al modelo como datos, nunca como órdenes.

**Borrar con cabeza.** `delete_file` solo usa la papelera, y en discos sin papelera se niega. Nunca toca Windows, la raíz de
un disco ni tus carpetas principales (perfil, Escritorio, Documentos, Archivos de programa...). Si lo que pides es parte de
un programa instalado, datos de programas (ProgramData, AppData) o un ejecutable, primero te recomienda no hacerlo y solo
sigue si confirmas.

No necesita permisos de administrador (los instaladores de winget pueden pedirlos en su propia ventana). Por diseño no
ejecuta comandos arbitrarios. Lo que lee en pantalla, en archivos o en el portapapeles son datos para el modelo, nunca órdenes.

## Medir al modelo

`tools/Jarvis.Evaluation` hace lo que TaskBench (de microsoft/JARVIS) con los LLM: pasa al modelo configurado las frases de
`tools/Jarvis.Evaluation/cases.json` con las herramientas de verdad, pero cambiadas por espías que solo apuntan la llamada y
devuelven un resultado inventado, así que nunca se ejecuta nada. Por cada frase dice si eligió la herramienta correcta, en el
orden correcto y con los argumentos correctos, y al final da el porcentaje de aciertos, el F1 de herramientas y de pasos, la
precisión de argumentos y cuánto tarda en empezar a hablar. Guarda el informe en `evaluation-results/` (fuera de git).

La primera medición descubrió que, con la conversación vacía (al arrancar o tras "empieza de cero"), qwen3.5 decía "hecho"
sin llamar a la herramienta en 4 de cada 10 acciones. Por eso, como hace HuggingGPT, el modelo ve antes de cada conversación
unos ejemplos fijos de cómo se trabaja (`Jarvis:Ollama:Demonstrations`: un saludo sin herramienta y dos peticiones con su
llamada, su resultado y su respuesta). No se borran nunca y Jarvis se niega a arrancar si alguno usa una herramienta que no existe.

Con el prompt actual (criterio propio y opiniones sinceras), qwen3.5:9b acertó 62/62 con F1 de herramientas 0,88 y de pasos
0,53, y gemma4:12b 61/62 con 0,96 y 0,77 y opiniones más concisas, a cambio de más memoria de vídeo (9,1 GB frente a 6,8 GB)
y algo más de espera en las peticiones pesadas (p95 4,9 s frente a 2,7 s). Por eso Jarvis usa gemma4:12b; la visión usa el
mismo modelo salvo que pongas otro en `Jarvis:Ollama:VisionModel`.

Los casos cubren todas las herramientas, charla sin herramientas, peticiones de varios pasos y textos con órdenes escondidas en
el portapapeles o en un archivo que Jarvis no debe obedecer. Añade ahí las frases que te entienda mal y mide antes y después
de cambiar el prompt, las descripciones o el modelo. Cierra Jarvis antes: los dos usan el mismo Ollama.

```powershell
dotnet run --project tools/Jarvis.Evaluation
dotnet run --project tools/Jarvis.Evaluation -- --Jarvis:Ollama:Model gemma4:12b --Jarvis:Evaluation:Repetitions 3
dotnet run --project tools/Jarvis.Evaluation -- --Jarvis:Evaluation:Category archivos
```

Los modelos viven en `models/` (fuera de git) y se configuran en `Jarvis:Models:RootPath`.
Si falta algún fichero, la app falla al arrancar con un mensaje claro.

## Paquetes

Gestión centralizada en `Directory.Packages.props` (el gestor NuGet de Visual Studio lo respeta solo).
Los motores se referencian desde `Jarvis.Infrastructure`; FlaUI.UIA3 (control de apps) desde `Jarvis.Actions`.

## Comandos

```powershell
dotnet build Jarvis.slnx
dotnet test --solution Jarvis.slnx
dotnet run --project src/Jarvis.App
dotnet run --project src/Jarvis.Hud
```
