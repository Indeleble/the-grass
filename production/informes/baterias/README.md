# Registro de baterías y soaks

Un archivo por cada vez que la sesión principal pasa la batería completa (`dotnet test TheGrass.sln`) o el `/soak-test`, con nada más compilando. Es lo que citan los cierres de historias (`/story-done lote`, ver `.claude/skills/story-done/SKILL.md`) para no repetir la batería por historia.

Nombre: `AAAA-MM-DD-<bateria|soak>.md` (si hay dos el mismo día, sufijo `-b`).

Formato:
```
# <Batería completa | Soak> del AAAA-MM-DD
**Commit**: <hash corto de main al empezar> · **Resultado**: PASS | PASS WITH CONCERNS | FAIL
- Presentation.Tests: <superadas>/<total>
- Simulation.Tests: <superadas>/<total>
- Fallos o tests en cuarentena: <ninguno | lista>
- Notas: <semilla y días del soak, hash, tiempo, lo que haya pasado>
```

Un cierre solo puede apoyarse en un registro si `git diff --stat <commit> HEAD -- src tests data` está vacío.
