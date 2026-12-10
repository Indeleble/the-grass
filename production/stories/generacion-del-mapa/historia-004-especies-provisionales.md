# Historia 004: Lista provisional de especies y sus validaciones

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-004-especies-provisionales
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8, F4 y «Dependencias» (contrato provisional)
**Pruebas**: `pruebas.md` de generación, CA-11h, CA-11n, CA-11o (parte de datos) y CA-20 (V15, V16, V21, V23, V24)
**Requisitos**: TR-mapa-006
**ADR**: ADR-0007 (aprobado); ADR-0009 D10 (aprobado)
**Resumen del ADR**: las especies son contenido en datos; la nopalera cabe fuera del rellano con su tope de densidad.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contenido en `data/` con IDs estables.
- Prohibido: valores de especie en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-11h: madera, leña y residuo ≥ 0 y no los tres 0; las xerófilas, 0 de madera y residuo > 0.
- [ ] CA-11n: V21 con k = 6,0875 pasa con 240 plantas y falla con 200.
- [ ] CA-20 para V15, V16, V23 y V24, nombrando la validación.

## Notas de implementación
- Contrato provisional: sustrato admitido, banda de distancia al agua, rango de edades, madera, leña y residuo por planta. Lo sustituye la épica de vegetación.
- [PREGUNTA: aplicada la recomendada] Ruta `data/ecology/vegetation/species.jsonc`.

## Fuera de alcance
- Historias 016 y 017: colocar las plantas. La parte de V24 que cuenta celdas viables se comprueba allí.

## Archivos
- data/ecology/vegetation/species.jsonc
- data/ecology/vegetation/species.schema.json
- src/Content/SpeciesBinding.cs
- src/Content/StarterPlantRules.cs
- src/Simulation/MapGeneration/PlantSpecies.cs
- tests/Simulation.Tests/Content/SpeciesDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 002
- Desbloquea: historias 016 y 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
