# Historia 012: Factor de velocidad (F1)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-012-factor-de-velocidad
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 y F1
**Pruebas**: `pruebas.md` (en borrador), CA-29, CA-30, CA-31, CA-33, CA-33b, CA-33c
**Requisitos**: TR-cam-001, TR-cam-010
**ADR**: ADR-0014 — Rutas (aprobado), D2; ADR-0004 (aprobado)
**Resumen del ADR**: `slowness` Q10 = 1024 / (f_superficie × f_agua × f_veg) de la celda de destino; Tobler por tabla de 2.001 entradas hecha con `DetMath.Exp`.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: enteros con redondeo fijo.
- Prohibido: `exp` de la BCL.
- Límite: sin asignaciones por consulta.

## Criterios de aceptación
- [x] CA-29 y CA-30: f(0) = 1,000, f(−0,05) = 1,191; 1,06 y 1,50 m/s con 10 %.
- [x] CA-31: grava al 20 % 0,54 m/s; sendero 1,32; densidad 1 da f_veg 0,7.
- [x] CA-33, 33b y 33c: factor de vado, 0 por encima del vadeo, pasarela sin agua ni barro.
- [x] Valor fuera de la tabla (|s| > 1000 ‰) se recorta al extremo; test de frontera.

## Notas de implementación
- Mirar `StepCost` y `ToblerTable` de `src/Simulation/Routing/` (geometría 016) antes de crear nada: si ya cubren Tobler, esta historia solo aporta `slowness`.
- **No se crea un segundo registro de parámetros.** El registro tipado de la 002 (`RoadMovementParameters` y sus registros) vive hoy en `src/Content/RoadMovementBinding.cs`, y `Simulation` no puede referenciar `Content`. Se mueve a `src/Simulation/Roads/RoadMovementParameters.cs`, como hace `LifecycleBinding` con `Settlers.Lifecycle`, y el binding lo construye. Ese traslado es un refactor: va en su propio commit, antes del test de esta historia. Desde las historias 025 y 026, el factor por sustrato no está en ese registro: es la tabla `road_surfaces` (`RoadSurface`, `src/Content/RoadSurfaceBinding.cs`), cuyo registro se traslada igual.

## Fuera de alcance
- 013: transitabilidad.

## Archivos
- src/Simulation/Roads/SurfaceSlowness.cs
- src/Simulation/Roads/RoadMovementParameters.cs (traslado desde `Content`)
- src/Content/RoadMovementBinding.cs
- tests/Simulation.Tests/Roads/SurfaceSlownessTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `b898e217`, CS0246 «RoadWadingRule no se encontró» (los tipos no existían).
**Verde final** (lo rellena /dev-story): `40ccd5d9`, 25/25 de `SurfaceSlownessTests` y batería rápida 1303 + 7348 en verde (`Roads` no tiene pruebas lentas).

## Dependencias
- Depende de: production/stories/caminos/historia-002-datos-de-desplazamiento-uso-y-pasarela.md; production/stories/geometria-compartida/historia-016-primitivas-del-paso-y-su-coste.md
- Desbloquea: historia 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones
- **El traslado de `RoadMovementParameters` y `RoadSurface` a `Simulation` no se ha hecho.** Obliga a añadir un `using` en `tests/Simulation.Tests/Content/RoadMovementDataTests.cs` y `RoadSurfaceDataTests.cs`, reclamados por `r113-montaje`. No hay un segundo registro de parámetros: `SurfaceSlowness` recibe los factores como argumentos; `RoadWadingRule` solo agrupa lo que compara el agua, en milímetros. El traslado hace falta antes de que la 016 lea los datos.
- `ToblerTable` (geometría 016) ya cubre f_pendiente; no se duplica. CA-29 y CA-30 se comprueban contra ella.
- La histéresis (estado intransitable) entra como `isImpassable`; la calcula quien tenga el estado (013). La excepción del colono que ya estaba en una pasarela cortada es de la 018.
- Sin soak (memoria «Cierre sin soak»).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SurfaceSlowness.cs, SurfaceSlownessTests.cs
1. Los registros de movimiento siguen en `Content` — Consecuencia: la 016 no puede leerlos desde `Simulation` — Propuesta: deuda (disparador: integrar `r113-montaje`, antes de la 016; refactor en commit propio).
2. Con los mínimos de F1 (0,06 × barro × vado × vegetación) la `slowness` Q10 pasa de 65 535; ADR-0014 D2 reserva 7 bytes por celda — Consecuencia: si la 016 la guarda en 2 bytes, desborda con datos válidos de un mod o de extremos de rango — Propuesta: deuda (disparador: historia 016; fijar el ancho o saturar).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
