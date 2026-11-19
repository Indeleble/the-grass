---
paths:
  - "tests/**/*"
  - "tools/SimCli/**/*"
---
# Reglas: tests y SimCli

- Un test falla por una sola razón. Sin dependencias de tiempo real ni de red.
- Los tests de la simulación usan semilla fija.
- La CLI de simulación acepta `--seed` y `--days` y escribe un resumen con el hash del estado, el hash del conjunto de `data/` y los mods cargados, para poder comparar ejecuciones.
- Un bug confirmado primero se reproduce con un test que falla y luego se arregla.
- Un test intermitente no se borra: se pone en cuarentena y se anota en `tests/suite-de-regresion.md`.
