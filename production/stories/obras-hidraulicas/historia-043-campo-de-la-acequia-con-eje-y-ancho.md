# Historia 043: El campo de la acequia lleva el eje, el ancho y el hondo (cálculo)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso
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

- [ ] Cada muestra lleva cuatro enteros de 16 bits: distancia al eje con signo, dirección del eje y turno (0 a 3), ancho con marca de punta, y solera sobre la más baja de la tesela. En una recta de 0,2 m a 0°, 20° y 45°, la distancia reconstruida en cualquier punto difiere ≤ 2 mm de la exacta; en un arco de 2 m, ≤ 13 mm.
- [ ] Una acequia de 0,2 m nunca desaparece: a lo largo de su eje, todos los puntos quedan dentro de la forma.
- [ ] Las acequias cercanas reciben turnos distintos y las muestras se reparten en grupos de 2 × 2.
- [ ] Un ramal entra en la otra acequia como mucho el radio de esta (AM6).
- [ ] Pie del talud `mín(0,15 m, 0,3 × ancho)`.
- [ ] En T, cruz, Y y puntas no salen espolones ni huecos: los casos del prototipo, con sus valores.
- [ ] El campo de las zanjas de 2 m no cambia ningún valor.
- [ ] Solo se rehacen las teselas que dice `DitchMirror`, y cada una en ≤ 2 ms.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/View/DitchField.cs
- src/Presentation/View/DitchShape.cs
- src/Presentation/View/DugFieldTile.cs
Tests: `tests/Presentation.Tests/View/DitchFieldTests.cs`.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 045.)
- [ ] /revisar-codigo aprobado.
