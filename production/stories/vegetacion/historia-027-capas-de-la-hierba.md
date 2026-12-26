# Historia 027: La hierba de cada celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r830-veg-027
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: ninguna (`src/Simulation/Vegetation/` ya existe y está autorizada).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 1 y 15; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-40 (rangos de h)
**Requisitos**: —
**ADR**: [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno (estado: aprobado); [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: 0008: las capas por celda las posee su sistema, con el trozo de 16 × 16; tope de 128 MB a 4 km (tabla D9); 0002: la vegetación corre en la fase 3, tras hidrología.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna
**Reglas del manifiesto**: determinista; valores en `data/`; escribir solo el estado propio; sin Godot, `float`, `Random` ni fechas del sistema.

## Criterios de aceptación
- [x] Cada celda guarda cobertura h, biomasa seca (regla 15) y humedad efectiva en tres capas densas `uint16`; una capa nueva empieza a 0 en todo el mapa. (`New_EveryCell_IsBareAndDry`, `SetEffectiveMoisturePct_WithinRange_IsKept`)
- [x] h y la seca usan la misma unidad entera, 1/3.000 de una cobertura plena (h plena = 3.000): al agostar n unidades, h baja n y la seca sube n. Tras 3.600 subidas y bajadas en una celda con semilla fija, agostado − guardado = 0. (`Wither_SomeOfTheCover_TurnsAsManyUnitsDry`, `Wither_ManyRisesAndFalls_KeepsAllThatWithered`)
- [x] La seca llega a 65.535: tras 21 agostamientos completos (63.000) cabe todo; el 22.º guarda 2.535 y devuelve 465. Nunca da la vuelta. (`Wither_MoreThanTheDryBiomassHolds_GivesBackWhatDoesNotFit`)
- [x] A 4 km (2.048 × 2.048) las tres capas ocupan 25.165.824 bytes (6 por celda), la cifra de la tabla D9. (`New_MapOfFourKilometres_TakesSixBytesPerCell`, sobre la memoria reservada de verdad)
- [x] El hash incluye las tres capas: un test por capa (cambiar una sola celda cambia el hash). (`Hash_CoverOfOneCell_ChangesIt`, `Hash_DryBiomassOfOneCell_ChangesIt`, `Hash_EffectiveMoistureOfOneCell_ChangesIt`)

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` La unidad 1/3.000 es una constante técnica comentada: error de h de 0,0002 por día, independiente de la biomasa de `data/`.
- `[PREGUNTA: aplicada la recomendada]` La humedad efectiva se guarda en 1/600 de punto (100 % = 60.000), otra constante técnica comentada: los porcentajes enteros, como el 10 y el 60 de la humedad provisional, son exactos. Un valor fuera de 0–100 o NaN se rechaza.
- Subir por encima de la cobertura plena o agostar más de lo que hay lanza un error: es un fallo de quien llama, no un caso del juego.
- `HerbDecay.Over` no se usa aquí: la capa solo guarda. Lo llama la 028, una vez al día, y pasa a la capa las unidades que sube (`Grow`) o agosta (`Wither`, que devuelve lo que no cabe).
- El sistema se llama `vegetation.herbaceous` en el hash. La capa no se monta en la partida hasta la 029.
- La seca se acumula sin pudrirse hasta que haya descomposición (F10, después del MVP).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousLayer.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousHashing.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousLayerTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**:

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousLayerTests" -m:1`, 2026-12-26, con las firmas devolviendo 0 y sin escribir nada. Fallan las aserciones de los criterios, por ejemplo:

```
Wither_SomeOfTheCover_TurnsAsManyUnitsDry      Expected: (2300, 700, 0)         Actual: (0, 0, 0)
Wither_ManyRisesAndFalls_KeepsAllThatWithered  Expected: 0                      Actual: 51185
Wither_MoreThanTheDryBiomassHolds_...          Expected: 63000                  Actual: 0
New_MapOfFourKilometres_TakesSixBytesPerCell   Range: (25165824 - 25166848)     Actual: 24
Hash_CoverOfOneCell_ChangesIt (y las otras 2)  Expected: Not 7988824770340639339, valores iguales
```

Con las firmas vacías solo pasan los casos que esperan 0 (capa nueva y humedad 0).
**Verde final** (2026-12-26, commit `534f4c10`): `HerbaceousLayerTests`, 20 pasan. Batería rápida (`Category!=Slow`), en tres partes complementarias: Presentation 2492 pasan; Simulation 9794 pasan (2775 + 7019) y 1 omitido; 0 fallan. Lentas de `Vegetation`: 12 pasan, 2 omitidos. `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` sin cambios, `comprobar-premisas` y `comprobar-deuda -Rama` sin hallazgos. SimCli (Release), semilla 1, día 1 12:00: `85950f9b58720786`, igual que la referencia.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente antes de integrar) · Archivos: `HerbaceousLayer.cs`, `HerbaceousHashing.cs`, `HerbaceousLayerTests.cs`
Sin hallazgos con consecuencia: aritmética entera sin vueltas, cada operación toca solo su celda, capas en orden canónico en el hash, constantes técnicas comentadas, test antes que implementación. No ha hecho falta refactor.

## Dependencias
- Depende de: 007 (en `main`, `7527745b`). Desbloquea: 028. No comparte archivos con hidrología.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
