# Historia 043: El campo de la acequia lleva el eje, el ancho y el hondo (cálculo)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1301-043
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1301-043)

## Contexto
**Origen**: ficha escrita suponiendo que gana la opción A de la [042](historia-042-prototipo-del-dibujo-de-02-m.md). Si gana otra, se rehace antes de pasarla a `Lista`. La propuesta la daba como una sola historia; contando archivos son dos: el cálculo (esta) y la tarjeta ([045](historia-045-el-terreno-talla-acequias-estrechas.md)).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5 y nota del 2026-12-29; ADR-0010 (aprobado), publicación.
**Ensamblados**: Simulation (publicación) y Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `PublishedDitch` da ancho, trazo, caras con su solera y celdas; no da el hondo elegido.
- `DitchField` y `DitchShape` calculan la distancia al pie del talud y la cota del fondo; `DugFieldTile` guarda dos números por muestra y lo comparten las zanjas de 2 m.

## Criterios de aceptación
Forma del campo: «A con dirección» del [prototipo](../../../prototypes/ancho-minimo-acequia/INFORME.md), «Cómo funciona la variante» y filas AM1 a AM6 del «Destino». El hondo no va en el campo ni se publica (AM3): el talud va de la solera al terreno.

- [x] Cada muestra lleva cuatro enteros de 16 bits: distancia al eje con signo, dirección del eje y turno (0 a 3), ancho con marca de punta, y solera sobre la más baja de la tesela. En una recta de 0,2 m a 0°, 20° y 45°, la distancia reconstruida en cualquier punto difiere ≤ 2 mm de la exacta; en un arco de 2 m, ≤ 13 mm. — `DitchAxisFieldTests.Samples_AreFourIntegersOfSixteenBits`, `…GivesASampleWithItsAxisItsWidthAndItsBed`, `…KeepsItsEdgeWithinTwoMillimetres`, `…WithinThirteenMillimetres`, `…SaysTheSameOnTheirBorder`
- [x] Una acequia de 0,2 m nunca desaparece: a lo largo de su eje, todos los puntos quedan dentro de la forma. — `DitchAxisFieldTests.Update_OfADitchOfTwoTenths_NeverDisappearsAlongItsAxis`
- [x] Las acequias cercanas reciben turnos distintos y las muestras se reparten en grupos de 2 × 2. — `DitchAxisFieldTests.Update_OfTwoDitchesThatComeNear_…`, `…OfDitchesFarApart_…`, `…WhenANeighbourGoes_KeepsTheTurnOfTheOther`
- [x] Un ramal entra en la otra acequia como mucho el radio de esta (AM6). — `DitchAxisFieldTests.Update_OfAWideBranchIntoANarrowDitch_…`, `…OfANarrowBranch_…`
- [x] Pie del talud `mín(0,15 m, 0,3 × ancho)`. — `DitchAxisFieldTests.ToeMm_IsThreeTenthsOfTheWidthUpToItsMost`
- [x] En T, cruz, Y y puntas no salen espolones ni huecos: los casos del prototipo, con sus valores. — `DitchAxisFieldTests.Update_OfAJunctionOrAnEnd_LeavesNoSpurAndNoHole` (14 casos), `…GivesTheSameSamplesWhateverTheOrder`
- [x] El campo de las zanjas de 2 m no cambia ningún valor. — `DugField`, `DugFieldTile`, `DitchField` y `DitchShape` sin cambios; sus tests siguen en verde
- [x] Solo se rehacen las teselas que dice `DitchMirror`, y cada una en ≤ 2 ms. — `DitchAxisFieldTests.Update_RemakesOnlyTheTilesThatTheChangeReaches`, `DitchAxisFieldTimeTests` (Release)

## Archivos
Producción: 3 (≤ 5), todos nuevos: el campo va al lado del actual, que no se toca, así que el juego dibuja como antes.
- src/Presentation/View/DitchAxisField.cs
- src/Presentation/View/DitchAxisShape.cs
- src/Presentation/View/DitchAxisTile.cs
Tests: `tests/Presentation.Tests/View/DitchAxisFieldTests.cs` y `DitchAxisReading.cs` (lee el campo como el sombreador del prototipo).

## Fuera de alcance
- La textura, el sombreador y los datos de aspecto (045). Mientras no esté la 045, el dibujo del juego tiene que seguir como hoy: si no se puede, las dos van en la misma rama.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada: lo publicado no entra en el hash.

## Dependencias
- Depende de: 039 y 042.
- Desbloquea: 045.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchAxisField" -m:1`, con las firmas vacías:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Presentation.View.DitchAxisField.Update(IReadOnlyList`1 ditches)
   at ...DitchAxisFieldTests.Update_OfADitch_GivesASampleWithItsAxisItsWidthAndItsBed()
Con error! - Con error: 43, Superado: 1, Total: 44
```
(El que pasa es el tamaño de la muestra, que ya fija la firma.)
**Verde final** (2027-01-01):
- `dotnet build TheGrass.sln -m:1`: 0 advertencias, 0 errores; `dotnet format --verify-no-changes`: limpio.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4141 pasan; Simulation 12380 pasan, 1 omitido; 0 fallan.
- `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~View"`: 3 pasan.
- `comprobar-deuda.ps1 -Rama`: sin deuda abierta en lo tocado.
- **Tiempo por tesela:** con la otra sesión compilando, una pasada en Release dio 2,04 ms (límite 2) y en Debug 4,27 ms; las siguientes en Release pasan. En esas mismas pasadas el test del campo actual, sin tocar, daba 4 a 6 ms. Repetir en reposo (con la 045).

## Decisiones propias
- El campo nuevo son clases aparte (`DitchAxisField`); la 045 lo conecta y retira `DitchField`.
- `[PREGUNTA: aplicada la recomendada]` El 0,3 y los 0,15 m del pie entran como parámetros (`DitchAxisSettings`). La 045, que lleva los datos de aspecto, tiene que poner el 0,3 en `data/`; el 0,15 ya está (`ditch_toe_inset_mm`).
- El turno de una acequia se conserva mientras no cambie su trazo, para que las teselas no marcadas sigan siendo ciertas. Tras cargar puede salir otro reparto (solo de dibujo).
- «Cercanas»: a menos de la suma de radios más dos diagonales de muestra (unos 0,7 m). Una muestra dibuja hasta una diagonal (354 mm) del borde.
- Un ramal que acaba sobre varias acequias entra como mucho el radio de la más estrecha.
- La solera va redondeada a 0,5 mm y la base de la tesela es un múltiplo: dos teselas vecinas dicen el mismo nivel.
- Límite heredado del prototipo: con más de cuatro acequias a menos de unos 0,7 m, alguna puede salir mal.

## Revisión de código
Revisión de la principal (2027-01-01): `production/informes/revisiones/previa-r1301-043.md`, aprobada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 045.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
