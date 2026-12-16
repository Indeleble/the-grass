# Historia 005: Alturas objetivo con talud y huella sobre la rejilla

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r72-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 8 y F4
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-02a, CA-02b, CA-31, CA-49, CA-51 (geometría)
**Requisitos**: TR-terra-010, TR-terra-011 (orden fijo de las celdas)
**ADR**: ADR-0008 (estado: aprobado), D3; ADR-0016 (estado: aprobado), D9
**Resumen del ADR**: la columna de cada celda da el sustrato y su ángulo; el cálculo es puro y puede correr fuera del hilo principal.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo lectura por `ITerrainReader`.
- Prohibido: cambiar la rejilla desde el cálculo del plano.
- Límite: acotado por `max_batter_width_m`.

## Criterios de aceptación
- [x] CA-02a, CA-02b: pendiente entre celdas ≤ 25° y ancho 2,14 m y 4,29 m (± una celda). `Of_ExcavationOfOneMetreInSilt…`, `Of_FillOfTwoMetresOverGravel…`
- [x] CA-31, CA-49: una superficie nueva de tierra más empinada que su ángulo no es construible; la ladera natural no tocada no cuenta. `Of_PlaneCutInSilt…`, `Of_PlaneFilledOverGravel…`, `Of_NaturalSlope…`
- [x] La huella es el área más los taludes que quedan fuera; el talud que no aterriza se marca por celda. `Of_Order_Footprint…`, `Of_FillOnSlope…`, `Of_BatterAtTheMaximumWidth…`
- [x] El talud de relleno usa el menor ángulo de tierra; el de corte, el de cada estrato. `Of_FillOfTwoMetresOverGravel…`, `Of_CutThroughTwoStrata…`, `Of_CutInRockUnderSilt…`

## Fuera de alcance
- Validez contra edificios, caminos y otros encargos (007, 014).

## Archivos
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/Footprint.cs
- src/Simulation/World/Terraforming/Batters.cs
- src/Simulation/World/Terraforming/ColumnGround.cs
- src/Simulation/World/Terraforming/SlopeCheck.cs
- src/Simulation/World/Terraforming/Batter.cs (tangente y cara vertical compartidas)
- tests/Simulation.Tests/World/Terraforming/TargetSurfaceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TargetSurfaceTests"`: todos los tests nuevos fallan con
`System.NotImplementedException : The method or operation is not implemented.` en `TargetSurface.Of`
(p. ej. `Of_ExcavationOfOneMetreInSilt_BatterHoldsTheAngleAndItsWidth`, `Of_PlaneCutInSilt_IsBuildableUpToItsAngleInAnyDirection`).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: 8604 pasan (Simulation 7485, Presentation 1119), 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio. Sin soak (el cálculo no está conectado a la simulación).

## Desviaciones y decisiones propias
- CA-51 (geometría) **no queda cubierta**: el talud sobre un muro dentro del área necesita los muros del encargo (historia 012), que este cálculo no recibe. [PREGUNTA: aplicada la recomendada: se cubre en la historia 012]
- Decisión del usuario (D50, 2026-12-13): el talud arranca en el borde de la zona dibujada, no en el centro de la última celda, y `max_batter_width_m` se mide igual. Aplicado en la historia 009 (commit `0f172ff1`); sustituye a la medida desde el centro que hizo esta historia.
- [PREGUNTA: aplicada la recomendada] Si el talud de una celda del borde no aterriza, se marca esa celda y sus celdas de talud no entran en la huella.
- D44 (2026-12-13): la marca por celda es dato de la simulación; en pantalla se dibuja como un trozo del borde de la forma dibujada, sin casilla (terraformación, CA-99).
- [PREGUNTA: aplicada la recomendada] En el borde del mapa el talud se recorta; no lo hace no construible.
- [PREGUNTA: aplicada la recomendada] Si un corte y un relleno de talud caen en la misma celda, manda el corte.
- [PREGUNTA: aplicada la recomendada] Superficie nueva: triángulos de celdas del área con las tres esquinas cambiadas, o con alguna cambiada si quedan más empinados que antes. Tolerancia de 1 unidad de cota (0,1 mm) por el redondeo.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TargetSurface, Batters, ColumnGround, SlopeCheck, Footprint, Batter
1. Duplicación del recorrido de estratos y de la tangente, y taludes mezclados en `TargetSurface` — Consecuencia: mantenimiento — Propuesta: arreglado en a41725b0
2. Cada celda del borde recorre su propio talud muestra a muestra; en encargos grandes con taludes anchos puede ser caro para la vista previa — Consecuencia: el plano tarda en responder — Propuesta: medir (disparador: historia 021, vista previa del plano)

## Dependencias
- Depende de: production/stories/terraformacion/historia-003-talud-y-muro-analiticos.md, production/stories/terraformacion/historia-004-tramos-y-orden.md y production/stories/rejilla-del-terreno/historia-004-columna-de-estratos.md
- Desbloquea: historias 007, 020 y 021 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
