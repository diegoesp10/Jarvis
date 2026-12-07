# Jarvis

- No comments anywhere in the code: no `//`, `/* */`, `///` XML docs, `<!-- -->` in csproj/props/XAML or `#` in `.editorconfig`. Names and small methods carry the intent.
- Code and identifiers in English; explanations to Diego in Spanish.
- Always the latest version of every package; Diego installs NuGet packages himself.
- Layers: `Jarvis.Core` (contracts + pipeline), `Jarvis.Infrastructure` (engine adapters), `Jarvis.Actions` (LLM tools), `Jarvis.App` / `Jarvis.Hud` (composition roots), `tools/Jarvis.Evaluation` (composition root that scores the LLM's tool calls against `cases.json`; run it after changing the prompt, tool descriptions or model).
-Hablar y contestar siempre en español, en todas las conversaciones e hilos.
