# Historia 030b: El aspecto de la hierba, en datos

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r842-veg-030b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (parte: los datos)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado); [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — datos y validación (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21); 0007 (decisión 11): los datos de presentación quedan fuera del contenido de la simulación y de su hash.
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16), 0007 = 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `terrain_view.jsonc` tiene el color de la hierba verde, el de la agostada, la curva entre h y la fuerza del color (puntos con h de 0 a 1, en orden creciente) y la cuota y el tope por fotograma del verdor, aparte de los de relieve y sustrato.
- [ ] El esquema rechaza un color mal escrito, un valor fuera de rango o una curva con menos de dos puntos; una curva desordenada se rechaza al cargar. Cada error nombra el archivo y el campo.
- [ ] `TerrainView` los da con tipo. Un archivo de la versión anterior del esquema se migra con los valores de hoy, como hizo la 023b-0.
- [ ] El hash del contenido no cambia.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Los valores son provisionales: la cuota la mide la 031, y los colores y la curva se ajustan en la 032b con las capturas. Partida para la cuota: la de relieve, 2 regiones y 32 trozos.
- No crea carpetas: no espera al permiso P-V.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/TerrainViewBinding.cs
- src/Content/TerrainViewRules.cs (el orden de la curva)
- Test: tests/Simulation.Tests/Content/TerrainViewDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit de carga, de rechazo y de migración, en verde.
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BaseData_TerrainView_HasTheLookOfTheGrass|FullyQualifiedName~Load_GrassCurveOutOfOrder" -m:1` → 4 fallan de 4:

```
Load_GrassCurveOutOfOrder_IsRejectedNamingFileAndField (3 casos)
  Assert.Contains() Failure: Sub-string not found
  String:    "schema_version"
  Not found: "h_fraction"
BaseData_TerrainView_HasTheLookOfTheGrass
  System.NotImplementedException (TerrainView.get_Grass, solo firma)
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 031, 032b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
