# Hosted Qwen3 14B in production, Qwen3 8B on Ollama in development

The original project runs `qwen3:8b` on Ollama. The public demo calls a pay-per-use API on OpenRouter instead, while development keeps using Ollama, with both behind one client interface. Low portfolio traffic does not justify a GPU, and prepaid credit without auto top-up puts a hard ceiling on what abuse can cost. OpenRouter stopped offering the 8B model by December 2026, so production uses Qwen3 14B, the next size up in the same family.

## Considered Options

- **GPU that scales to zero**: truer to the original, but costs more and makes visitors wait for the model to load. A cold load took 101 seconds on the development laptop.
- **Tunnel to the development laptop**: free, but the demo goes down whenever the laptop sleeps.
- **14B in development too**: it does not fit in the laptop's 6 GB of graphics memory.

## Consequences

The two models may not answer alike, so the extraction tests must be run against both.
