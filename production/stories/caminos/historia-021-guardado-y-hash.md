# Historia 021: Guardado y hash de caminos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 010b-3, la 016 y la 023)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-021-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), «Pendiente de arquitectura»
**Pruebas**: `pruebas.md` (en borrador), CA-55
**Requisitos**: TR-cam-011
**ADR**: ADR-0012 — Guardado (aprobado); ADR-0002 D11; ADR-0014 D3 (líneas 141 y 346: los dos pasos son estado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: se guarda la red, el uso, el barro, los estados, el agua de cada sitio, `RouteGridStep` y `DailyChangeStep`; la rejilla de rutas se reconstruye.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ISavableState`; nombres en inglés.
- Prohibido: guardar derivados.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-55 (sin el colono que cruza): red, uso, barro, estados (con el estado anterior de un Bloqueado) y agua de cada sitio idénticos tras cargar.
- [ ] `RouteGridStep` y `DailyChangeStep` se guardan y entran en el hash; tras cargar valen lo mismo.
- [ ] El hash con y sin guardar a mitad coincide.
- [ ] Una referencia a un tipo de camino ausente sigue la política de IDs ausentes.

## Notas de implementación
- La rejilla de rutas se reconstruye al cargar y se comprueba igual a la incremental.
- El encargo de terraformación de cada tramo (010b-2) se guarda con la red.
- Las secciones de guardado y de hash se declaran aquí; registrarlas en SimCli y en el juego es de ADR-0029.

## Fuera de alcance
- El colono que cruza (rutas).

## Archivos
- src/Simulation/Roads/RoadsSaving.cs
- src/Simulation/Roads/RoadsHashing.cs
- tests/Simulation.Tests/Roads/RoadsSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010b-3-construir-el-plano.md (sin hacer; con ella, 010b-1 y 010b-2, sin hacer); historia-016-rejilla-de-rutas.md (sin hacer); historia-023-agua-de-un-sitio.md (sin hacer); 029c (los pilares de la pasarela se guardan con el tramo y entran en el guardado y el hash). Ya disponibles: historia-015-barro-e-infiltracion.md (implementada) y production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md (hecha)
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
