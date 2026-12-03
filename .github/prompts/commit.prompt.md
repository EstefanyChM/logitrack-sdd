---
description: Propone el comando git commit según la sección 7 de copilot-instructions.md
---
Revisa los cambios actuales con `git diff` y `git diff --staged`, y propón el commit siguiendo la sección 7 de `.github/copilot-instructions.md`.

- No ejecutes `git add` ni `git commit`.
- Entrega el resultado como el comando listo para copiar, en un bloque de código: `git commit -m "mensaje"`.
- Si los cambios mezclan propósitos que deberían ir en commits separados, entrega un bloque por commit y, antes de cada uno, la lista de archivos que le corresponden, para que yo los prepare con `git add`.
- Sin explicaciones adicionales.