# Historia 003: La red como estado

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r75-caminos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** para crear `src/Simulation/Roads/` y `tests/Simulation.Tests/Roads/`.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 1 y «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-45 y CA-46 (identidad de tramos)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (aprobado); ADR-0006 — Entidades (aprobado)
**Resumen del ADR**: trazos canónicos en milímetros; filas con identificador `long` en orden canónico.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tablas de entidades; índice por trozo (`NetworkChunkIndex`).
- Prohibido: `float`.
- Límite: consultas por trozo, sin recorrer la red entera.

## Criterios de aceptación
- [x] Nodos (posición y altura) y tramos (tipo, ancho, modos, trazo canónico, estado) son filas con ID estable; los camino agrupa sus tramos. (`Rows_KeepWhatWasGivenAndStableIds`, `Road_GroupsItsSectionsInIdOrder`)
- [x] Estados del tramo según la tabla «Estados y transiciones» de la especificación: Confirmado sin empezar, En obra, Bloqueado, Construido, Cortado, En reemplazo, Desmantelando y los finales Cancelado, Partido, Desmantelado y Sustituido. Cada fila de la tabla tiene un test; una transición que no está en la tabla lanza `InvalidOperationException`. (`Apply_RowOfTheTable_MovesToTheTarget`, `Apply_PairOutsideTheTable_Throws`)
- [x] Bloqueado guarda el estado del que venía (Confirmado sin empezar o En obra) y «Bloqueado → el estado del que venía» vuelve exactamente a ese; Bloqueado → Cancelado distingue sin empezar (no deja nada) y empezado (encargo a Cerrando, lo hace la 011). (`Blocked_RemembersTheStateItCameFrom`, `CancellingABlockedSection_TellsWhetherItHadStarted`)
- [x] En reemplazo → Construido o Cortado vuelve al estado que tenía al entrar (una pasarela cortada mientras estaba En reemplazo vuelve a Cortado); desde un estado final no sale ninguna transición. (`CancellingAReplacement_…`, `EnteringAReplacement_…`, `Apply_FromAFinalState_Throws`)
- [x] El índice por trozo se actualiza al añadir, quitar y dividir; «reconstruido = incremental». (`ChunkIndex_…`)
- [x] Determinismo: mismas operaciones, misma exportación canónica. (`Export_…`)

## Notas de implementación
- Usa las tablas de `Simulation.Entities` y `NetworkChunkIndex`.
- Esta historia solo implementa la máquina de estados; quién dispara cada transición lo dicen las historias que la usan (010 y 011 confirmar, editar y desmantelar; 018 y 023 agua; Bloqueado y Partido, las obras ajenas, fuera de la épica por ahora).
- El «agua de un sitio» no es un estado del tramo: es por sitio (historia 023).

## Fuera de alcance
- 004–008: validación. 010: comandos. 021: guardado y hash.

## Archivos
- src/Simulation/Roads/RoadNetwork.cs
- src/Simulation/Roads/RoadNode.cs
- src/Simulation/Roads/RoadSection.cs
- src/Simulation/Roads/RoadSectionState.cs
- src/Simulation/Roads/RoadSectionTransitions.cs
- tests/Simulation.Tests/Roads/RoadNetworkTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadNetworkTests"` con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 62, Superado: 0, Omitido: 0, Total: 62 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings, `dotnet format --verify-no-changes` correcto y `dotnet test TheGrass.sln`: Simulation 7574/7574, Presentation 1119/1119 (64 de `RoadNetworkTests`).

**Desviaciones**: sin `/soak-test` (no hay sistema montado que ejecute la red; indicado por la sesión principal). La versión del manifiesto se actualiza de 2026-12-08b a 2026-12-12b (sus cambios no tocan caminos). La carpeta `Roads/` se crea con el encargo de la sesión principal.

**Decisiones propias**:
- La máquina de estados no mira el tipo de camino: «Desmantelado» frente a «Desmantelando» y «Cortado» solo en pasarela los decide quien la llama (011, 018).
- Se recuerdan dos marcas: `HasStarted` (de dónde venía un Bloqueado y si un Cancelado dejó algo) e `IsCut` (el agua, solo En reemplazo y Desmantelando; la cambia `SetWaterCut`).
- Un tramo en estado final sale del índice por trozo y conserva su fila hasta `RemoveSection`.
- `Split` pone el original en Partido y añade los restos con la condición que tenía; con cero restos sirve para la pasarela.
- El tipo se guarda como id de contenido y se exporta como texto; `WriteState` recibe la tabla (el `IHashableState` es de la 021).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Roads/*`, `tests/Simulation.Tests/Roads/RoadNetworkTests.cs`
1. Nodos y caminos no se quitan — Consecuencia: al borrar o partir tramos quedan nodos huérfanos en el estado y en el hash — Propuesta: deuda (disparador: historia 011).
2. `AddSection` no comprueba que el tipo exista en el contenido ni que los modos sean valores definidos — Consecuencia: un borrador erróneo solo fallaría al exportar — Propuesta: deuda (disparador: historia 010, que valida el comando).

## Dependencias
- Depende de: production/stories/entidades/historia-001-tabla-e-identidad.md; production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md; production/stories/geometria-compartida/historia-017-indice-por-trozo-de-la-red.md
- Desbloquea: historias 004, 011, 019, 021 y 023 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
