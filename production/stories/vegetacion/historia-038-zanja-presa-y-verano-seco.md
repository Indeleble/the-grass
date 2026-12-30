# Historia 038: Zanja, presa y verano seco, comprobados

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1060-veg038
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Fantasía del jugador»; reglas 15 y 18; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-40 (hierba) y lo que CA-38 dice de la herbácea
**Requisitos**: TR-veg-003
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0002 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
Los umbrales son la recomendación aplicada, sin medir `[PREGUNTA: aplicada la recomendada]`. «Máximo del sitio» es el objetivo de F8 con agua de sobra: 1 en limo y arcilla, 0,375 en arena y 0,125 en grava.
- [x] Zanja: con agua en la zanja, al final del primer verano las celdas a 2 m o menos tienen al menos el 80 % de su máximo, y el erial a 20 m o más, h ≤ 0,1.
- [x] Presa: el mismo mapa pequeño de prueba (un cauce de pocas celdas), con la misma semilla, con un muro y sin él; el agua de cada caso la da el solver de la CPU. Al final del verano, la orilla del embalse tiene al menos el 80 % de su máximo; esas mismas celdas sin muro, el 25 % o menos.
- [x] Las celdas de la presa que se comparan están a 12 m o más del agua en el mapa sin muro: más cerca, el río ya las tiene verdes.
- [x] Verano sin tocar nada: se mide y se anota cuántos metros de franja verde pierde la orilla del río entre el final de la primavera y el del verano. Es un dato para el usuario, sin umbral.
- [x] Verano seco: donde se retira el agua la hierba se agosta, y su masa sigue en la celda como hierba seca (diferencia 0 en la unidad mínima). Cuando vuelve el agua, reverdece.
- [x] CA-38 (hierba): una franja regada de forma constante tiene h > 0,3 a las 2 estaciones, en limo.
- [x] Sin tocar nada, en el cauce de prueba de 3 × 0,5 m: el test calcula una vez la foto de agua de cada estación (solver de la CPU con el caudal de esa estación, distinta en primavera y verano) y las repite cada año. Al final de la primavera del año 10, la superficie con hierba de la ribera es al menos el 90 % de la del año 2, y mayor que 0. Solo comprueba que la hierba no deriva con un río que se repite; que el río del valle real se mantenga no se ve aquí: lo recoge la 039.
- [x] CA-40 (hierba): en 5 años, h, la seca y H_ef no salen de su rango.
- [x] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Consecuencias de no tener evaporación ni infiltración (2026-12-25)
Con la humedad por cercanía (040), la hierba solo se agosta donde el agua se va. Hoy en la partida nada baja el agua quieta: ni se evapora, ni se filtra, ni la hierba la bebe.
- **Un embalse, una charca o una zanja llena no bajan en verano.** Su hierba sigue verde siempre, también si el agua quedó aislada del río.
- **El verano solo se nota en el río,** que baja al 10 % del caudal de primavera. Se agosta la franja de fuera, tan ancha como lo que se retire la lámina.
- **Es probable que la orilla del río no pierda nada** (estimación de la revisión r819 con Manning, **sin medir**: cauce de 3 × 0,5 m, pendiente de ~0,0006, unos 35 cm de agua en primavera y 9 cm en verano). Los dos calados caben en el cauce y superan los 5 cm visibles, así que la orilla del agua no se movería; solo se retiraría lo que desborde en el pico de 3 días.
- **También se agosta lo que el jugador deja sin agua:** quitar una presa, vaciar o cortar una zanja.
- **El erial no se agosta:** nunca tuvo hierba, porque no llueve.
- **La franja verde es de unos 10 m, no de 2 a 4.** A la hierba le basta un 15 % de humedad, que la regla da hasta 11,2 m del agua; a 12 m ya no crece.
- **No es de golpe:** al irse el agua, la hierba nota la sequía unos 4 días de juego después y luego pierde alrededor de un 17 % al día como mucho.
No se añade ninguna regla para simular el verano: lo decide el usuario (épica, preguntas 17 y 18).

## Notas de implementación
- **Escenarios sobre mapas pequeños de prueba, no sobre la partida entera** `[PREGUNTA: aplicada la recomendada]`: 10 años son 600 días de juego (15 por estación) y la partida completa tarda unos 40 min en 30. Se montan la capa de hierba, la cercanía (040) y el paso diario con sus datos de `data/`. El agua es una foto fijada por el test (zanja y verano seco), una foto por estación repetida cada año (CA-40 y año 10) o el solver de la CPU sobre un cauce y un muro de pocas celdas (presa). El dato de la franja del río usa el cauce de 3 × 0,5 m con el caudal de cada estación. Si un escenario pide código de producción, la historia para y lo dice.
- **Diferencia con `pruebas.md` (borrador):** CA-40 pide la semilla `veg-01` sobre la partida y CA-38 un aporte de agua por SimCli; aquí son mapas de prueba con semilla fija del test y sin SimCli. CA-40 no comprueba así los rangos sobre el valle real; CA-38 se cubre solo en su parte de herbácea.
- Al nacer en verde, el **Fallo inicial** es la aserción del umbral ejecutada sin la zanja o sin la presa.
- Llevan `[Trait("Category", "Slow")]` si pasan de 10 s. No cambia código de producción: si un umbral falla, el dato va al usuario para calibrar; no se ajusta el umbral.
- Hoy en la partida no llueve (`AbsentRain`): el único verde sale del río, la zanja y la presa. Las pruebas se hacen así.
- Con los caudales aprobados el río baja en verano al 10 % del de primavera, pero no se seca. Si por eso la orilla sin presa sigue verde, es un dato para el usuario (spike de ecología, pregunta 5).
- El hueco de los árboles (CA-36, CA-39 y las leñosas de CA-38) es de después del MVP.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- tests/Simulation.Tests/Vegetation/MvpScenariosTests.cs (nuevo)
- tests/Simulation.Tests/Vegetation/VegetationSoakTests.cs (nuevo)
- Test: los dos de la lista

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (commit `4bcf9c493`, sin código de producción; `dotnet test tests/Simulation.Tests -c Release -m:1 --filter "FullyQualifiedName~MvpScenariosTests|FullyQualifiedName~VegetationSoakTests"`):
- Sin agua en la zanja: `Ditch_…` `Assert.InRange() Failure … Actual: 0`; `WateredStrip_…` `column 2: 0`; `DrySummer_…` `Assert.True() Failure`.
- Sin caudal en el río: `Banks_…` `year 2 0 green cells and 0 units` (`Assert.True() Failure`); `Summer_…` `0 m at the end of spring`; `Grass_ForFiveYears_…` `No summer withered any grass`.
- Sin muro (el caso «con muro» usa las fotos sin él, con el río corriendo): `Dam_…` `silt with the wall: 0`.

**Arreglo de la revisión previa** (2026-12-28): el agua de los tests entraba sin el factor de calendario (6,09 veces menos que en el juego). `TestRiver.Flow` lo aplica ahora desde `data/game/time`. Las cifras de abajo son las medidas con ese caudal; los umbrales no han cambiado y ninguno falla.

**Verde final**:
- Las dos clases nuevas en Release: 13 de 13.
- Rápidas (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`): Presentation 3460 y Simulation 11054 correctas, 0 fallos, 1 omitida.
- `dotnet format --verify-no-changes` de los dos archivos: correcto.
- Sin lentas de otras carpetas, SimCli ni soak: no cambia código de producción ni `data/`.

**Criterios y tests**

| Criterio | Test | Medido |
|---|---|---|
| Zanja | `Ditch_AtTheEndOfTheFirstSummer_…` (4 sustratos) | se cumple |
| Presa y sus celdas | `Dam_AtTheEndOfSummer_…` (108 celdas) | con muro, mínimo: limo y arcilla 0,990; arena 0,371; grava 0,124. Sin muro: 0 |
| Franja en verano | `Summer_OnTheRiverLeftAlone_…` | ver abajo |
| Verano seco | `DrySummer_…` | se cumple, comprobado día a día |
| CA-38 (hierba) | `WateredStrip_…` | se cumple |
| Año 10 | `Banks_AtTheEndOfTheTenthSpring_…` | año 10 igual al año 2 (2401 celdas verdes con cauce de 1 celda, 2402 con 2); el río se repite, así que solo dice que la hierba no deriva |
| CA-40 (hierba) | `Grass_ForFiveYears_StaysInItsRanges` | se cumple con los veranos 2 y 4 sin río: las celdas verdes de la fila medida se agostan; hierba seca 25580 al acabar el verano del año 2 y 51160 el del 4 (cauces de 2 y de 4 m) |

**Dato para el usuario: la franja del río en verano** (limo, cauce recto de prueba, pendiente 0,0006, solver de la CPU; 0,365 m³/s en primavera y 0,0365 en verano; «verde» es h > 0,3; medido lejos del desagüe):

| Cauce | Calado primavera | Calado verano | Desborde en primavera | Franja de una orilla: primavera → verano |
|---|---|---|---|---|
| 1 celda (2 m) | 47 cm | 11,3 cm | 0 m | 10 m → 10 m |
| 2 celdas (4 m) | 26,6 cm | 7,4 cm | 0 m | 10 m → 10 m |

- La orilla **no pierde franja verde** en verano (0 m). La celda más verde acaba el verano con h = 1.
- El agua no desborda el cauce de 50 cm y en verano sigue por encima de los 5 cm visibles (`visible_min_depth_m`): la orilla del agua no se mueve. Con 1 celda la primavera se queda a 3 cm del borde.
- Coincide con la estimación de «Consecuencias».
- La foto no lleva la avenida de primavera: lo que desborde en ella no está medido. Tampoco el valle real (pozas, meandros): lo recoge la 039.

**Decisiones propias**
- El cauce de 3 m no cabe exacto en celdas de 2 m: se prueba con 1 y con 2.
- Pendiente 0,0006, orilla llana en el cauce recto; en la presa, ladera que sube 0,1 m por celda y muro a 1,6 m del lecho.
- «Franja verde» y «superficie con hierba»: celdas con h > 0,3 (en el año 10 se comprueba además la suma de coberturas).
- La foto de cada estación no lleva la avenida de primavera.

## Revisión de código
Revisión previa (`production/informes/revisiones/previa-r1060-veg038.md`): dos hallazgos (caudal sin factor de calendario y ficha con ese dato), arreglados; falta el repaso del revisor.
- Solo tests: nada de `src/` ni `data/`. Semilla: el solver y la hierba no sortean nada.
- Umbrales, los de los criterios; parámetros de hierba, caudales y factor de calendario, los de `data/`.
- El rojo de verano seco cambió de forma en el verde: comparar la masa con la del último día de primavera era incorrecto (la hierba aún crece unos días); ahora se comprueba cada día que lo que pierde de verde pasa a seco.
- `MvpScenariosTests.cs` lleva tres clases (tests, `GrassPlot`, `TestRiver`) para no salir de los dos archivos de la ficha; las usa también `VegetationSoakTests`.
- El río del juego ya no retira la orilla en verano: CA-40 deja sin río los veranos 2 y 4 (el caso límite del año seco, que hoy no se da) y mira la hierba seca de la orilla lejos del desagüe. **Fallo inicial** (commit `19440cf43`, con el río en todos los veranos): `Grass_ForFiveYears_…` falla en los dos cauces, `Assert.All() Failure: 10 out of 10 items in the collection did not pass` (ninguna celda verde tiene hierba seca).

## Dependencias
- Depende de: 021b, 029.
- Desbloquea: 039.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo; la hierba en grava se revisa aparte (032b queda abierta)
