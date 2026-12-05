---
description: Propone el comando git commit según la sección 7 de copilot-instructions.md
---
SOLO PROPONES. Aunque este comando se llame commit, está prohibido ejecutar `git add`, `git commit`, `git push`, `git reset` y `git commit --amend`. Solo puedes usar `git status`, `git diff`, `git diff --staged` y `git log`.

Revisa los cambios actuales y propón el commit siguiendo la sección 7 de `.github/copilot-instructions.md`.

- Entrega el resultado como el comando listo para copiar, en un bloque de código: `git commit -m "mensaje"`.
- Si los cambios mezclan propósitos que deberían ir en commits separados, entrega un bloque por commit y, antes de cada uno, la lista de archivos que le corresponden, para que yo los prepare con `git add`.
- Si no hay cambios pendientes, dilo y no propongas nada.
- Sin explicaciones adicionales.