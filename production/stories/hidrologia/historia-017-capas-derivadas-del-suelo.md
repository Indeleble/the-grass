# Historia 017: Capas derivadas del suelo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-017-capas-derivadas-del-suelo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/` y `data/water/hydrology/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 7 y 15, F2, F3 y Parámetros por sustrato
**Pruebas**: `pruebas.md` (en borrador), CA-09e, CA-10g, CA-13e
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D9; ADR-0008 D3
**Resumen del ADR**: hidrología deriva en `Simulation`, de la columna de estratos y de los datos del sustrato, las capas por celda que usa el núcleo, por trozos sucios.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation, Content
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética entera; recalcular solo los trozos sucios.
- Prohibido: que la materia orgánica cambie la hidráulica.
- Límite: coste proporcional a las celdas cambiadas.

## Criterios de aceptación
- [ ] CA-09e: grava sobre arcilla da la k de la capa armónica y W_max = 120 mm.
- [ ] CA-10g: W_campo y H_campo ponderadas por retención.
- [ ] Los cinco sustratos tienen sus cinco propiedades en datos; falta una o `retencion × espesor_capa` < 5 mm se rechaza al cargar.
- [ ] Al cambiar la columna de una celda solo se recalcula su trozo.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` Las propiedades hidráulicas son «de suelo» (sin implementar): van en `data/water/hydrology/substrate_hydraulics.jsonc` con `x-ref` al catálogo de sustratos, sin tocar `data/world/substrates/`. Suelo puede moverlas.
- La tabla se registra en `src/Content/BaseGameContent.cs` (ADR-0029 D1; montaje 004) y en la lista propia de `WorldTimeDataTests`.

## Fuera de alcance
- 018–021: usar las capas.

## Archivos
- data/water/hydrology/substrate_hydraulics.jsonc
- data/water/hydrology/substrate_hydraulics.schema.json
- src/Content/SubstrateHydraulicsBinding.cs
- src/Simulation/Water/SoilLayers.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Water/SoilLayersTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md; production/stories/rejilla-del-terreno/historia-004-columna-de-estratos.md; production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historias 018 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
