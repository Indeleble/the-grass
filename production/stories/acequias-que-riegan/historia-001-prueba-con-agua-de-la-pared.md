# Historia 001: Prueba con agua de la acequia con pared

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR5
> **Estado**: Bloqueada (visto bueno del usuario a los criterios)
> **Capa**: Núcleo
> **Tipo**: Prototipo
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: la acequia con pared cruza una hondonada con el fondo más alto que el terreno. Nada de eso está medido, y la épica no deja escribir la pared (AR6) sin esta prueba.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas de la acequia con pared y del cruce de muros.
**Pruebas**: CA-61, CA-62, CA-63 y CA-43 (la parte de la pared).
**Requisitos**: TR-ohid-001, TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1 a D4.
**Ensamblados**: ninguno de `src/`; código copiado en `prototypes/` · **APIs de Godot**: ninguna, salvo que haya que medir en la GPU

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchCells` deja el suelo de la zanja en la menor solera de la celda y **nunca por encima de la celda**: una solera más alta que el terreno no existe para el agua.
- `TerrainEdit.ObstacleRise` ya eleva la cota efectiva de una celda; así cuentan los muros para el agua.
- El agua de una cara mira **las dos celdas** que la tocan.

## Opciones que se miden
- **A. Celdas elevadas.** Se elevan con `ObstacleRise` las celdas de la cadena hasta el borde de la acequia y la zanja se talla encima. El núcleo del agua no cambia.
- **B. Fondo por encima de la celda.** Cambia `DitchCells`, `DitchLevel`, `ChannelFlux` y el sombreador. **Solo se mide si A no cumple.**

## Montaje
Gemela de CPU copiada, celdas de 2 m (`GridResolve.CellSizeMm`, las del juego), acequia de 0,5 × 0,5 m, aportes del 25 % y del 80 % de la sección llena, 2 h de juego.
1. Hondonada de tres caras de 0,60 m (CA-62) y de 1,00 m (el tope, CA-63).
2. Hondonada con una esquina de 90° dentro, y otra a 45°.
3. Extremo de la acequia sobre la pared, abierto y cerrado.
4. Aporte mayor que la sección: el agua rebosa por encima de la pared.
5. La acequia corre sobre un muro de tres celdas y gira encima (CA-43).
6. **Referencia**: la misma acequia excavada en terreno llano, sin hondonada.

## Criterios de aceptación
Fijados antes de medir. `[PREGUNTA: aplicada la recomendada: tolerancias de 5 % en caudal y 10 % en altura, las mismas de la historia 034 de obras]`
- [ ] Caudal de régimen tras la hondonada: el de la referencia ± 5 %.
- [ ] Altura del agua antes, dentro y después de la hondonada: la de la referencia ± 10 %.
- [ ] Sin rebose, 0 unidades de agua en las celdas de fuera de la acequia, también en la esquina (CA-61).
- [ ] Con rebose, el agua cae al terreno de la hondonada y no vuelve a entrar por debajo del borde.
- [ ] Balance de masa exacto a la unidad y ninguna celda negativa en todos los casos.
- [ ] Courant ≤ 1 en todas las caras una vez mojada la cabecera.
- [ ] Mismo hash con 1 y 16 hilos.
- [ ] Al quitar la elevación (acequia demolida), el agua que quedaba se reparte por el terreno sin perder una unidad.
- [ ] El informe dice **qué celdas hay que elevar** (una o las dos de cada cara, y las de las esquinas): es el dato que falta para decidir qué ocupa la pared (C7).
- [ ] Solo si se adopta B: los mismos casos en la GPU con el mismo resultado que la gemela, y el coste del paso anotado.

## Si un criterio no se cumple
No se ajusta la tolerancia. Se mide B; si tampoco cumple, la sesión para y **decide el usuario**.

## Archivos
Producción: 0 (≤ 5).
Prototipo: `prototypes/spike-acequia-con-pared/` (código copiado, sin referenciar `src/`) y su ficha `docs/30-investigacion/spike-acequia-con-pared.md`, con `## Destino` completo. La fila de `prototypes/indice.md` la escribe la principal.

## Fuera de alcance
- Construir, dibujar y pagar la pared: historias [028](historia-028-datos-y-solera-de-la-pared.md) a [032](historia-032-dibujo-de-la-pared.md).
- El conducto bajo un muro ([021](historia-021-conducto-en-la-gemela.md)).

## Preguntas abiertas
- El usuario da el visto bueno a los criterios y a sus tolerancias antes de medir (lo pide `/spike`). Una sesión sin ventana no puede pedírselo: se le pregunta antes de repartirla.

## Deuda
Ninguna conocida; no toca `src/`.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- **Depende de**: el visto bueno del usuario; ninguna historia.
- **Desbloquea**: 028 a 032, junto con la decisión C7.

## Evidencias
- **Tipo**: Prototipo · **Exigido**: ficha del spike con la medida de todos los criterios, cumplan o no.
- **Fallo inicial**: no aplica.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
