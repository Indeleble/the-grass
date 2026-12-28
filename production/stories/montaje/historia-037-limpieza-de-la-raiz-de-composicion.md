# Historia 037: Limpieza de la raíz de composición: carga dañada, manejadores exigidos y puertos

> **Épica**: montaje · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m1, m2, m3 y m4 de `2026-12-19-montaje-guardado-revision-independiente.md` (r396), agrupados por su recomendación. Si al recontar contra `main` salen más de 5 archivos de producción, partir en 037a (m1 y m4) y 037b (m2 y m3).
> **Especificación**: transversal; `partida/guardado` · **ADR**: ADR-0029 D3 (falla al montar), ADR-0012

## Criterios de aceptación
- [ ] CA-H037-1 (m1): `WorldLoader.cs:49` convierte en «dañado» (con el nombre de la sección) también `ArgumentException`, `OverflowException` e `IndexOutOfRangeException` al importar, no solo `InvalidDataException`; test con una sección que lanza `ArgumentOutOfRangeException`: `Load` devuelve el resultado «dañado», no la excepción.
- [x] CA-H037-2 (m4), hecho en `sesion/r1068-grabacion` al pagar TD-174 (`CommandQueueTests.RequireHandlers_WithATypeThatHasNone_ThrowsNamingOnlyIt`): `CommandQueue.RequireHandlers()` tras los `Handle` del constructor de la raíz: un tipo de comando registrado sin manejador falla al montar (ADR-0029 D3), no al emitirse; test con un tipo sin manejador.
- [ ] CA-H037-3 (m2): se quita el puerto muerto `SessionPorts.RoadFootprints` (`:53`, `GameSession.cs:93-101`) y `DeferredRoadFootprints` pasa a `internal` con el destino fijado una sola vez (`SessionTerraformingPorts.cs:68-73`).
- [ ] CA-H037-4 (m3): `IStoragePort` como puerto de `SessionPorts`, ligado a `storage`, y `mining` en la lista de ausentes; con un `INeedSources` real el listado de ausentes de la cabecera de SimCli y el comportamiento del desalojo coinciden (test).
- [ ] CA-H037-5: sin cambio de hash en la partida base; cada punto con su test antes.

## Archivos
Producción: m1 2 (`WorldLoader.cs` y la excepción), m2 3, m3 2-3. Recontar contra `main` y partir si pasan de 5. Tests no cuentan.

## Dependencias
Depende de: montaje 019/027 (hechas). Registro: `hallazgos-abiertos.md` (r396). Antes de montar 019c-1a si toca los mismos archivos de la raíz.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
