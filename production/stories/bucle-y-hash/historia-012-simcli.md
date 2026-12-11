# Historia 012: `tools/SimCli` mínimo

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: main (sesión admin del 2026-12-11)
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 1 de ADR-0002
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D11; ADR-0007; ADR-0009 D7; ADR-0011
**Resumen del ADR**: SimCli corre sin ventana con el ejecutor en línea e imprime hash total y por sistema, hash de `data/`, mods, sucesos de aviso y contadores de rechazos.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (tools/SimCli)**:
- Obligatorio: ejecutor en línea, mismo código de paso que el juego; imprime hashes, hash de `data/`, mods y contadores; admite hash en cada paso; prepara la semilla igual que `Game`.
- Prohibido: Godot y `WaterGpu`.
- Límite: sin presupuesto aprobado.

## Criterios de aceptación
- [ ] CA-B012-1: `SimCli --seed 1 --days 2` dos veces, en procesos distintos, imprime los mismos hashes a mitad y a final de cada día, el hash de `data/` y la lista de mods (vacía).
- [ ] CA-B012-2: con `--hash-each-step` y `--per-system` imprime además esos hashes; imprime los contadores de rechazos (y los sucesos de aviso cuando existan).
- [ ] CA-B012-3 (parseo): `--days` no entero o ≤ 0, `--seed` ausente, argumento desconocido o repetido → mensaje que lo nombra y código de salida distinto de 0; datos no válidos → lista de errores y código distinto de 0.
- [ ] Rendimiento: imprime el tiempo total y por paso, fuera de las líneas que se comparan.

## Notas de implementación
- La semilla es un texto que `Simulation` no normaliza. Mientras no exista `Presentation` con el recorte y la normalización NFC, SimCli pasa el argumento tal cual y solo admite ASCII sin espacios. (confirmado por el usuario, 2026-12-05: se enlaza el normalizador compartido cuando exista)
- Sin sistemas reales todavía: el mundo es el reloj, la cola y los datos cargados.
- Deuda a resolver aquí, por ser quien compone el primer mundo real (origen: historia 011):
  - TD-331: un sistema que no se pase a `SimulationWorld` queda fuera del hash sin error.
  - TD-332: la semilla y `world_step_s` no entran en el hash ni están en la lista de ADR-0002 D11. Cambiar la lista del ADR requiere aprobación.

## Fuera de alcance
- Agua, mods reales, generación.

## Archivos
- tools/SimCli/SimCli.csproj
- tools/SimCli/Program.cs
- tools/SimCli/SimCliOptions.cs
- tools/SimCli/RunReport.cs
- TheGrass.sln
- tests/Simulation.Tests/SimCli/SimCliProcessTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit que lanza el proceso, escrito antes que la implementación y en verde; /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SimCliProcessTests"` con `Program.Main` en `NotImplementedException`: `Con error: 26, Superado: 0, Total: 26`. SimCli no imprime nada, p. ej. `Run_HashEachStep_PrintsOneHashPerStep: Expected: 2520 · Actual: 0` y `Run_PerSystem_...: Actual: []`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md; historia-004-datos-de-tiempo-del-mundo.md; production/stories/registro-de-contenido/historia-002-hash-del-contenido.md
- Condición previa (permiso del usuario, no concedido): crear el proyecto nuevo `tools/SimCli` y la carpeta `tests/Simulation.Tests/SimCli/`.
- Desbloquea: /soak-test en todas las épicas; historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
