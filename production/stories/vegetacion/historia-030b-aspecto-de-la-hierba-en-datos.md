# Historia 030b: El aspecto de la hierba, en datos

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r842-veg-030b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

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
- [x] `terrain_view.jsonc` tiene el color de la hierba verde, el de la agostada, la curva entre h y la fuerza del color (puntos con h de 0 a 1, en orden creciente) y la cuota y el tope por fotograma del verdor, aparte de los de relieve y sustrato. — `BaseData_TerrainView_HasTheLookOfTheGrass`, `Load_GrassQuotaAndCap_AreReadApartFromThoseOfTheRelief`
- [x] El esquema rechaza un color mal escrito, un valor fuera de rango o una curva con menos de dos puntos; una curva desordenada se rechaza al cargar. Cada error nombra el archivo y el campo. — `Load_GrassColourBadlyWritten_*`, `Load_GrassCapOutOfRange_*`, `Load_GrassCurveOutOfShape_*`, `Load_GrassCurveOutOfOrder_*`, `Load_GrassValueThatIsMissing_*`
- [x] `TerrainView` los da con tipo. Un archivo de la versión anterior del esquema se migra con los valores de hoy, como hizo la 023b-0. — `Load_EarlierVersion_IsMigratedWithTheGrassOfTheBaseGame`
- [x] El hash del contenido no cambia. — `Load_GrassChangedInData_DoesNotChangeTheHashOfTheContent`, `BaseData_TerrainView_StaysOutOfTheHashOfTheContent`
- [x] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba. — solo se leen datos al cargar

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

**Verde final** (2026-12-26, sobre `2799f9cc`):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2492 de 2492; Simulation 9908, 0 fallan, 1 omitido.
- Lentas (`data/` cambió): `Content` 381 de 381, `Session` 30 de 30, `SimCli` 27 de 27.
- `dotnet format --verify-no-changes` sin cambios. Sin soak: datos de presentación, fuera del hash.

**Tras la revisión previa** (2026-12-26):
- H1: el test de migración compara con literales. Falla en sus 2 casos al cambiar en la migración el verde `#5f8a3a` por `#5f8a3b` (`Expected: Blue = 58 · Actual: Blue = 59`); valor restaurado.
- H2: `RoadColour` pasa a `ColourField`. H3: `<param>` que faltaban en `TerrainView` y cabecera de la ficha.
- Verde: rápidas, Presentation 2492 de 2492 y Simulation 9908, 0 fallan, 1 omitido; lentas de `Content` 381 de 381; `dotnet format` sin cambios.

**Cambio de esquema:** `terrain_view` 2 → 3, con migración (la 1 encadena 1 → 2 → 3).

**Deuda:** `comprobar-deuda` sin EXACTAS; ningún disparador de las CARPETA se cumple.

**Decisiones propias** (valores provisionales, los fijan 031 y 032b):
- `[PREGUNTA: aplicada la recomendada]` Verde `#5f8a3a`, agostada `#c2ad68`.
- `[PREGUNTA: aplicada la recomendada]` Curva (h, fuerza): (0, 0), (0,12, 0,45), (0,37, 0,75), (1, 1). Refuerza la cobertura escasa de grava y arena (decisión 14 de la épica).
- `[PREGUNTA: aplicada la recomendada]` Cuota 2 regiones y tope 32 subidas, como el relieve.
- `[PREGUNTA: aplicada la recomendada]` La curva exige h estrictamente creciente; no exige empezar en h = 0, acabar en h = 1 ni que la fuerza crezca.

## Revisión de código
Autorrevisión (2026-12-26), tras `comprobar-premisas` (sin hallazgos) y la batería de arriba. Veredicto: APROBADA (falta la independiente antes de integrar).
- El orden de la curva, que el esquema no puede escribir, lo comprueba `TerrainViewRules`, también sobre lo que componen los mods.
- Los valores de la migración van congelados en el código, como los de la versión 2: la migración da lo mismo aunque luego cambie `data/`.
- `using` revisados leyendo: ninguno sobra.

## Dependencias
- Depende de: ninguna.
- Desbloquea: 031, 032b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
