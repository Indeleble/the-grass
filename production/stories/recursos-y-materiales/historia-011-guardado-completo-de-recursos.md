# Historia 011: Continuidad de recursos al guardar y cargar, e ID ausente

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (mods y guardado)
**Pruebas**: criterios de ADR-0012 (validación 1, 3 y 10)
**Requisitos**: TR-guardado-003, TR-recur-004
**ADR**: ADR-0012 — Guardado y carga (D1, D4, D11, aprobado)
**Resumen del ADR**: recursos exporta lotes, reservas, viajes y montones en orden de id con listas de IDs de texto; un ID ausente rechaza la carga.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo exportado reconstruye lo que entra en el hash.
- Prohibido: guardar totales derivados.
- Límite: —

## Criterios de aceptación
- [ ] CA-REC011-1: con reservas, viajes en curso y montones, N pasos = N/2 + guardar + cargar + N/2.
- [ ] CA-REC011-2: un recurso quitado (mod de datos) rechaza la carga nombrando el ID y el sistema.
- [ ] CA-REC011-3: cantidades negativas o reservas mayores que el lote al importar se rechazan como corruptas.
- [ ] Determinismo: es el objeto de la historia.
- [ ] Rendimiento: sin impacto por paso.

## Notas de implementación
- Los totales de existencias se reconstruyen en `RebuildDerived`.

## Fuera de alcance
- Formato en disco: épica de guardado.

## Archivos
- src/Simulation/Resources/ResourceState.cs
- src/Simulation/Resources/ResourceSaveCodec.cs
- tests/Simulation.Tests/Recursos/ResourceContinuityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story): 2026-12-11, 4 de 10 con error: dos casos de CA-REC011-3 con sumas que desbordan (uno se aceptaba, otro lanzaba `OverflowException`), CA-REC011-2 (`IndexOutOfRangeException` sin nombrar el recurso) y CA-REC011-1 («two piles are in one cell»: vaciar una carga quitaba de la tabla el montón de la celda 0, fallo de la historia 009, corregido en un commit aparte con su test).
**Verde final** (lo rellena /dev-story): 2026-12-11, `dotnet test --filter Resources|CommandRules`: 238 correctas, 0 con error. SimCli y `/soak-test` aplazados: no hay línea base.

**Criterios**: CA-REC011-1 `SaveAndLoadHalfWay_GivesTheStateOfTheContinuousRun` (600 pasos, con reservas, cargas y montones al guardar); CA-REC011-2 `Load_WithoutResourcesTheSaveNames_IsRejectedNamingThemAndTheSystem`; CA-REC011-3 `Load_AWrongAmount_IsRejectedAsCorrupt` (8 casos). Los totales se reconstruyen en `RebuildDerived` y no se guardan.

**Decisiones**:
- No se crea `ResourceSaveCodec.cs`: la codificación ya vivía en `ResourceState` desde historias anteriores y separarla sería un refactor aparte.
- Con un recurso ausente, `ResourceState` rechaza nombrando todos los suyos; la lista de todos los sistemas (CA-GUA005-3) la juntará la carga de la historia guardado-005. [PREGUNTA: aplicada la recomendada]
- La continuidad se prueba sobre el estado de recursos y su cola vacía entre pasos; los comandos de recursos aún no tienen codec para guardar una cola pendiente.

## Revisión de código
2026-12-11, autorrevisión (sin sesión aparte): **aprobada**. Sin estado nuevo ni cambio de formato; errores en inglés; sumas de la carga en `Int128`. `ResourceState.cs` pasa de 300 líneas: candidato a separar el códec.

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-009-traspasos-indivisibles.md; production/stories/guardado-y-carga/historia-004-continuidad-en-memoria.md
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
