# Historia 010: Escala con carga sintética y soak

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: main (sesión admin del 2026-12-11)
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), escala de colonos; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 4, 8 (parte sintética) y 10 de ADR-0006
**Requisitos**: TR-colonos-001, TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D7, D10
**Resumen del ADR**: escala de diseño 1.000 colonos y 10⁵ plantas; 10⁶ medida dentro de presupuesto con hilos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation, tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: soak con semilla fija sin deriva de coste, hash ni memoria.
- Prohibido: presupuestos medidos en integración continua.
- Límite: cierre del día ≤ 50 ms con 10⁵ plantas; paso normal sin agua p99 ≤ 4 ms (1.000 colonos).

## Criterios de aceptación
- [x] CA-E010-1: mismo hash con 1, 4 y 24 hilos en un cierre sintético con 10⁵ y 10⁶ filas, con altas y bajas. — `Close_With1_4And24Threads_GivesTheSameHashes`, `Close_OfEachDay_RemovesAndAddsPlantsAndColonists`
- [x] CA-E010-2: en SimCli, una carga sintética activada solo para el test durante muchos días no crece en memoria con altas y bajas repetidas ni deriva en coste. — con el ejecutor en línea de SimCli, sin tocar SimCli (confirmado, 2026-12-05): `Soak_ManyDaysOfBirthsAndDeaths_DoesNotGrowInMemory`, `Soak_SameDaysTwice_GivesTheSameHash` y, explícito (memoria y coste), `Soak_AThousandDaysAtDesignScale_KeepsMemoryAndCostFlat`
- [x] Rendimiento: informe con bytes por fila, alta, baja, compactación y recorrido de 1.000 colonos y 10⁵ / 10⁶ plantas sintéticas, medido en la máquina de referencia. — `production/informes/rendimiento/rendimiento-entidades-010-2026-12-11.md` (i7-13700HX)

## Notas de implementación
- La carga sintética vive en tests y no es contenido del juego. La medida con la planta real es de la épica de vegetación (criterio 8).
- Si SimCli necesitara una opción para activarla, parar y consultar. (confirmado por el usuario, 2026-12-05: el soak sintético se hace con un test largo marcado, sin tocar SimCli)
- De la revisión de la 008: no se han medido los MB/s de la exportación (límite del manifiesto). Los ids se escriben uno a uno y cada referencia a contenido consulta un HashSet y un Dictionary; medirlo con 10⁶ plantas.

## Fuera de alcance
- Plantas reales.

## Archivos
- tests/Simulation.Tests/Entities/SyntheticWorld.cs
- tests/Simulation.Tests/Entities/ScaleDeterminismTests.cs
- tests/Simulation.Tests/Entities/ScaleSoakTests.cs
- production/informes/rendimiento/ (informe con fecha)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en verde, informe de medidas y /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Entities.Scale"` con `SyntheticWorld` solo en firmas: `Con error: 5, Superado: 0, Total: 5`, los cinco con `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` (batería completa, una vez) → 697 + 6.127 pasan, 0 fallan; `dotnet format --verify-no-changes` limpio; `validar-docs.ps1`: 0 errores.

**Soak**: `Soak_AThousandDaysAtDesignScale_KeepsMemoryAndCostFlat` en Release: 1.000 días, 10⁵ plantas, 1.000 colonos; memoria +8.008 B, cierre 1,536 → 1,517 ms, hash `c2f4c98a90c8aba5`. Esta historia no cambia `src/`; el soak de SimCli de este commit es el anotado en bucle-y-hash 012. Sin línea base (`/soak-test`: `NOT ASSESSED` por línea base).

**Desviaciones**
- En `main`, sin rama de historia (sesión admin).
- Las medidas se hacen con tests explícitos dentro de `ScaleSoakTests.cs`.

**Decisiones propias**
- «Test largo marcado» = `Explicit = true`, como los demás de rendimiento; en la batería normal corren una versión corta (300 días, 10⁴ plantas) que solo mira memoria y hash. `[PREGUNTA: aplicada la recomendada]`
- Cifras del test (no de balance): tolerancia de memoria 512 KiB, deriva de coste máxima 1,25×, mortalidad sintética 2 % (plantas) y 1 % (colonos) al día, bloques de 4.096 filas. `[PREGUNTA: aplicada la recomendada]`

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión; fases de Godot N/A) · Archivos: SyntheticWorld.cs, ScaleDeterminismTests.cs, ScaleSoakTests.cs, informe
1. La deriva de coste solo la mira el soak explícito — Consecuencia: una regresión de coste no salta en `dotnet test` — Propuesta: deuda (disparador: el primer sistema diario real, que debe ejecutar este soak o el suyo).
2. El alta mide 46–58 ns por fila (con 4–5 columnas y crecimiento) frente a los 8,4 ns de ADR-0006 con la carga de SP-3; las dos medidas no son comparables — Consecuencia: ninguna hoy — Propuesta: deuda (disparador: criterio 8 de ADR-0006, historia de vegetación).
3. La compactación es una pasada en serie por todas las columnas (~10 ns por fila: ~10 ms con 10⁶) — Consecuencia: se come parte de los 50 ms del cierre con 10⁶ plantas — Propuesta: deuda (disparador: criterio 8; ADR-0006 D7 ya admite compactar por bloques).
4. El test de memoria lee el montón de todo el proceso (corre solo, sin paralelismo) — Consecuencia: un hilo ajeno que reserve memoria podría hacerlo intermitente — Propuesta: descartar mientras no falle.

## Dependencias
- Depende de: production/stories/entidades/historia-007-bloques-en-paralelo.md; historia-009-importacion-y-continuidad.md; production/stories/bucle-y-hash/historia-012-simcli.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
