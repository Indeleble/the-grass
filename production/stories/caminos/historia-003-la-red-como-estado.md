# Historia 003: La red como estado

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r75-caminos
> **Versión del manifiesto**: 2026-12-08b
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
- [ ] Nodos (posición y altura) y tramos (tipo, ancho, modos, trazo canónico, estado) son filas con ID estable; los camino agrupa sus tramos.
- [ ] Estados del tramo según la tabla «Estados y transiciones» de la especificación: Confirmado sin empezar, En obra, Bloqueado, Construido, Cortado, En reemplazo, Desmantelando y los finales Cancelado, Partido, Desmantelado y Sustituido. Cada fila de la tabla tiene un test; una transición que no está en la tabla lanza `InvalidOperationException`.
- [ ] Bloqueado guarda el estado del que venía (Confirmado sin empezar o En obra) y «Bloqueado → el estado del que venía» vuelve exactamente a ese; Bloqueado → Cancelado distingue sin empezar (no deja nada) y empezado (encargo a Cerrando, lo hace la 011).
- [ ] En reemplazo → Construido o Cortado vuelve al estado que tenía al entrar (una pasarela cortada mientras estaba En reemplazo vuelve a Cortado); desde un estado final no sale ninguna transición.
- [ ] El índice por trozo se actualiza al añadir, quitar y dividir; «reconstruido = incremental».
- [ ] Determinismo: mismas operaciones, misma exportación canónica.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-001-tabla-e-identidad.md; production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md; production/stories/geometria-compartida/historia-017-indice-por-trozo-de-la-red.md
- Desbloquea: historias 004, 011, 019, 021 y 023 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
