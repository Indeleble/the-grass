# Historia 017: Capas derivadas del suelo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-017-capas-derivadas-del-suelo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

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
- [x] CA-09e: grava sobre arcilla da la k de la capa armónica y W_max = 120 mm. — `Layers_OfGravelOverClay_…`
- [x] CA-10g: W_campo y H_campo ponderadas por retención. — `Layers_OfGravelOverSilt_…`
- [x] Los cinco sustratos tienen sus cinco propiedades en datos; falta una o `retencion × espesor_capa` < 5 mm se rechaza al cargar. — `Load_ASubstrateWithoutAHydraulicProperty_…`, `Load_ARetention…`
- [x] Al cambiar la columna de una celda solo se recalcula su trozo. — `Refresh_AfterAChangedColumn_…`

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
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilLayersTests"`, solo con las firmas: 10 fallan y 6 pasan (16); 9 con `System.NotImplementedException` en `SoilLayers` y `Load_ARetentionUnderFiveMillimetres_…` con `Assert.Single() Failure: The collection was empty`. Pasan las de propiedad ausente (ya las rechazaba el esquema de sustratos).
**Verde final** (lo rellena /dev-story): `SoilLayersTests` 16/16. Rápidas (`--filter "Category!=Slow"`): Presentation 1303/1303, Simulation 7393/7394; el que fallaba (`SpanishRemnantsTests`, un signo `×` en un mensaje de `Content`) se corrigió y pasa. Lentas de `Water` y `Content`: 387/387. `dotnet format --verify-no-changes` limpio. Sin /soak-test (orden de la sesión).

## Desviaciones y decisiones
- **No se crea `data/water/hydrology/substrate_hydraulics.jsonc` ni su esquema.** La nota de implementación está desfasada: las cinco propiedades ya están en `data/world/substrates/substrates.jsonc` (registro `Substrate`, con esquema que las exige). Una segunda tabla les daría dos dueños. `SubstrateHydraulicsBinding.cs` queda solo con la regla de los 5 mm, registrada en `BaseGameContent` (una línea). `WorldTimeDataTests` no cambia. `[PREGUNTA: aplicada la recomendada]`
- Humedad lateral de una capa con varios sustratos: media de `k_lateral` ponderada por el espesor (el agua de lado corre a lo largo de los estratos). La especificación (F7) solo dice «el sustrato de la capa activa de b». `[PREGUNTA: aplicada la recomendada]`
- No se derivan aún el umbral de seco (sale de W_max y `dry_max_moisture_pct`: 021), el tramo (023) ni la máscara de caras (021).
- `SoilLayers` no se monta todavía en la partida: su consumidor es la historia 032.

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md; production/stories/rejilla-del-terreno/historia-004-columna-de-estratos.md; production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historias 018 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SoilLayers.cs`, `SubstrateHydraulicsBinding.cs`, `BaseGameContent.cs` (la hizo la misma sesión)
1. `SoilLayers.Refresh` recorre la versión de todos los trozos en cada llamada — Consecuencia: coste fijo por trozo del mapa aunque no cambie nada — Propuesta: medir con SimCli cuando se monte (032).
2. CA-13e (la materia orgánica no cambia la hidráulica) se cumple porque las capas no la leen; no hay test — Consecuencia: al implementar `mo_pct` nadie avisaría de que se ha colado — Propuesta: deuda (disparador: primera historia de suelo con `mo_pct`).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
