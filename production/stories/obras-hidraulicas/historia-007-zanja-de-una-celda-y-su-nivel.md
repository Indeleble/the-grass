# Historia 007: La zanja de una celda y el nivel del agua en ella (derivados, gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH1, OH3 (marca por trozo de la gemela) y OH10
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1105-acequia-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: una celda con acequia guarda el agua primero en la zanja (fondo bajo el terreno, superficie de 0,5–2 m² en vez de 4 m²), y su superficie libre es la que mueve el agua por sus caras. ADR-0020 D1 la define como **derivada, no estado**. Es la pieza que usan el caudal (009), el planificador (010) y la lámina publicada (009, 012); la GPU hará la misma cuenta con la misma cuantización.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 (el agua del canal es agua de las celdas, sin almacén aparte).
**Pruebas**: CA-01 (la cota de la celda no cambia).
**Requisitos**: TR-agua-015, TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D1 («Zanja de una celda», ancho nominal también con la compuerta cerrada) y D3 (marca por trozo en la gemela, PFc `[PREGUNTA: aplicada la recomendada del spike S-7d, como en la fila OH3]`); `docs/20-arquitectura/agua-nucleo.md` §6.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- La gemela guarda la tabla cuantizada de la 002; ninguna clase deriva zanjas. El lado de una cara es `FaceSide(Surface, Bed, Water)` con `Surface = bed + water` (`src/Simulation/Water/FaceMoves.cs:78-83`).

## Criterios de aceptación
- [x] `DitchCells`: por celda con alguna cara con fila, el **fondo** (la solera más baja de sus caras, como cota absoluta en unidades de agua) y la **superficie en planta** = ½ · Σ (ancho × largo) de sus caras, o ancho × largo de su única cara en un extremo, en enteros (cm²). Se actualiza con cada `ChannelEdit` (alta, cambio, borrado) solo en las celdas tocadas. Test antes (aserción que falla: una cadena recta alineada de 3 caras de 0,5 m da 1 m² en la celda central; hoy no hay zanja).
- [x] `DitchLevel`: la superficie libre η de una celda con zanja, en enteros. Con el agua `W` de la celda en unidades de cota sobre 4 m² (la de `WaterState`) y la superficie `S` en cm²: capacidad de la zanja `C = ⌈S · (cota − fondo) / 40.000⌉` (redondeo hacia **arriba**) en las mismas unidades; con `W ≤ C`, η = mín(cota, fondo + ⌊W · 40.000 / S⌋) (redondeo hacia abajo y tope en la cota; el porqué, en «Decisiones»; la 012 copia esta misma cuenta en la GPU); con `W > C`, η = cota + (W − C). Sin zanja, η = cota + W, bit a bit con `FaceSide` de hoy. Tests de frontera: W = 0 (η = fondo), W = C (η = cota en las dos ramas, sin salto), W = C + 1 (η = cota + 1). Propiedad con 10.000 pares (S, W) de semilla fija: η monótona en W, η ≥ fondo, y aritmética en `long` sin desbordar con S = 4 m² y la mayor cota del mapa.
- [x] Una cara con fila en el borde del mapa cuenta para su única celda; test.
- [x] La celda de una unión de tres o más caras usa la misma fórmula `[PREGUNTA: aplicada la recomendada de ADR-0020 D1: sin medir con agua (OH11)]`; un test lo fija.
- [x] OH10: la superficie usa el **ancho nominal** aunque la apertura sea 0 (D1); test.
- [x] Marca por trozo en la gemela: un trozo está marcado si alguna celda con zanja está a ≤ 2 celdas de él; se recalcula con cada `ChannelEdit`. Sin canales, ningún trozo marcado.
- [x] Reconstruido = incremental: derivar todo de la tabla de una vez da lo mismo que aplicar las ediciones una a una (test con 200 ediciones barajadas, y lo mismo con dos semillas distintas).

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/Water/DitchCells.cs (nuevo: fondo, superficie y marca por trozo)
- src/Simulation/Water/DitchLevel.cs (nuevo)
- src/Simulation/Water/CpuWaterSolver.cs (las mantiene al aplicar `ChannelEdits`)
Tests: `tests/Simulation.Tests/Water/DitchCellsTests.cs`, `DitchLevelTests.cs` (nuevos).

## Fuera de alcance
- Usar η en el caudal (009) y en la lámina publicada (009).
- El bit «extendida» de TFx (solo con conductos: OH5).

## Deuda
- `comprobar-deuda.ps1 -Archivos src/Simulation/Water/CpuWaterSolver.cs`.

## Qué cambia en el hash, la huella y el soak
Nada: son derivados y todavía nadie los lee en el paso.

## Dependencias
- Depende de: 002.
- Desbloquea: 009, 010, 011.
- En paralelo con: 003, 004, 005, 008.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con las firmas vacías): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Ditch"`
- `DitchCellsTests.ShutGate_KeepsTheNominalWidth` (y el resto de la clase): `Assert.True() Failure` (no hay zanja).
- `DitchCellsTests.Incremental_IsTheSameAsDerivedAtOnce`: `Assert.NotEmpty() Failure: Collection was empty`.
- `DitchLevelTests.*`: `System.NotImplementedException`.

**Verde final**: `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` limpio; agua: 1007 rápidas y 47 lentas (Release) en verde. Tests de la historia: `DitchCellsTests`, `DitchLevelTests`. No cambia el hash (nadie lee los derivados en el paso).

**Decisiones** `[PREGUNTA: aplicadas las recomendadas]`:
- La capacidad de la zanja se redondea hacia **arriba** y η se limita a la cota de la celda: así W = C da la cota en las dos ramas sin salto, también cuando S · hondo no es múltiplo del área de la celda (con redondeo hacia abajo habría un escalón).
- La «cota de la cara» es la menor de sus dos celdas (como en la 003), sobre el lecho efectivo del solver (terreno más obstáculo); en el borde, la de su celda.
- Las zanjas y marcas se rehacen también con un `ElevationEdit` (mueve la cota de las caras), no solo con `ChannelEdit`.
- La marca de «a 2 celdas o menos» cuenta también en diagonal.

**Deuda**: `comprobar-deuda` sin deudas EXACTAS; CARPETA TD-434, TD-452 y TD-485: ningún disparador se cumple con esta historia.

## Revisión de código
Fecha: 2026-12-29 · Revisión independiente de r1107 (`production/informes/revisiones/previa-r1105-acequia-agua.md`): la lógica, sin defectos · Archivos: `DitchCells.cs`, `DitchLevel.cs`, `CpuWaterSolver.cs`
1. Hallazgo 6 (menor): faltaba esta sección, y el segundo criterio no decía el redondeo hacia arriba ni el tope en la cota. — **Corregido** en la ficha; el código no cambia.

Repaso del revisor: aprobado (2026-12-29).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin uso en el paso: N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
