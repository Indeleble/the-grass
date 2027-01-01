# Historia 054: Una acequia inclinada no se llena de más

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: `sesion/r1238-031-032`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (implementada la opción 1, aprobada por el usuario; creada y medida)

## Contexto
Defecto encontrado en la [031](historia-031-agua-entre-zanja-excavada-y-acequia.md). Una cara no puede sacar más de un cuarto del agua de su celda en un subpaso (`ChannelFlux`). El planificador cuenta la onda y no la velocidad del agua: si `v · Δt / L` pasa de 1/4, el tope sujeta el caudal y la acequia se llena de más (21 % con 0,5 m de ancho y 31 % con 1 m, a pendiente 0,01 y paso de 60 s). Es la misma causa que la [050](historia-050-el-tope-frena-la-acequia-en-pendiente.md).
**ADR**: ADR-0020 (aprobado), D1 y D4. Nota a D1 aprobada por el usuario (2026-12-31): texto en «Nota propuesta para ADR-0020»; la aplica la principal.

## Criterios de aceptación
- [x] Test antes: `TheWideSlopingDitch_IsAsDeepAsAloneWithTheSubstepsOfTheGame` (031) sin `Skip`.
- [ ] Con los subpasos del juego, la altura de régimen a pendiente 0,01, 0,02 y 0,05 es la de 32 subpasos por cada 2 s, ± 5 %. — **a medias**: 0,01 y 0,02 cumplen con el paso de 60 s y solo la acequia en el mapa (`ASlopingDitch_IsAsDeepAsWithManySubsteps`); 0,05, solo con los 170 subpasos que ya pide la charca del valle (`ASteepDitchOfTheValley_…`). El resto de 0,05 pasa a la pregunta al usuario de la [050](historia-050-el-tope-frena-la-acequia-en-pendiente.md).
- [x] Balance exacto y ninguna celda negativa, también en los casos de `ChannelNarrowTests`. Gemela y GPU, en paridad. — `NoCellGivesMoreThanItHas`, `WaterUnderTheGround_LeavesOnlyAlongTheDitch`, `WaterUnderTheGround_StaysBetweenShutGates`, `TheMass_IsExact_AndNoCellGoesNegative`; arnés `channel-water-shares` y `channel-water-shares-shut`
- [x] Coste medido antes de aplicar nada (abajo), y antes y después («Coste del arreglo»).

## Medida (2026-12-31): contar la velocidad en el planificador
La velocidad sale de la gemela: acequia recta de 100 m, 30 min y 32 subpasos por paso de 2 s. Los subpasos que harían falta en el paso de 60 s son `240 · v / L` `[cálculo]`, para que la cara más rápida no llegue al tope.

| Acequia | v máxima | Subpasos con caras de 2 m | Con caras de 1 m |
|---|---|---|---|
| 0,5 × 0,3, pendiente 0,01, 30 L/s | 0,65 m/s | 78 | 157 |
| 1 × 0,5, pendiente 0,1, 60 L/s | 1,17 | 140 | 281 |
| 0,5 × 0,3 llana, con un escalón de 1 m, 30 L/s | 1,75 | 210 | 419 |
| 1 × 1, pendiente 0,01, 800 L/s | 2,32 | 278 | 556 |
| 1 × 1, pendiente 0,05, 1.800 L/s | 3,62 | **435** | **870** |

Hoy la charca del valle ya pide unos 189, y una acequia de 1 m llena, 139 (caras de 2 m) o 278 (caras de 1 m).

GPU, `channel-valley-cost` con N fijado a mano (RTX 4070 Laptop, valle de 4 km, semilla 1, mediana de 10 pasos). A 5x, un paso cada 5 fotogramas `[cálculo]`:

| Subpasos | ms por paso | ms por fotograma a 1x | A 5x (presupuesto: 4) |
|---|---|---|---|
| 189 (hoy, la charca) | 26 | 1,1 | 5,2 |
| 278 (hoy, peor acequia) | 37 | 1,5 | 7,4 |
| 420 (escalón de 1 m, caras de 1 m) | 55 | 2,2 | 11 |
| 435 | 58–59 | 2,3–2,4 | 12 |
| 870 (peor caso) | 115–117 | **4,6–4,7** | **23** |

CPU: la gemela (SimCli en Release, 8 hilos, semilla 1, un día con río) pasa de 199 ms por paso con los subpasos de hoy a 588 con 435 fijados (× 3). Con 870 no se ha medido.

**Conclusión (contar la velocidad):** el peor caso cuesta 3,1 veces más, no cabe en los 4 ms ni a 1x, y a 5x se notaría. Lo paga todo el mapa, y basta una acequia pequeña con un escalón para doblar lo de hoy. **No se ha aplicado.**

## Opciones (el usuario eligió la 1, 2026-12-31)
1. **Repartir el tope entre las caras con canal (recomendada).** Con el agua bajo el terreno, cada cara con canal puede sacar 1/n del agua de la celda, siendo n sus caras con canal: la mitad en un tramo, en vez de un cuarto. No añade subpasos. Prototipo en la gemela, descartado, con los subpasos que elige hoy el planificador:

   | Acequia | Altura hoy | Con el reparto | Correcta |
   |---|---|---|---|
   | 0,5 × 0,3, pendiente 0,01 | 0,120 | 0,114 | 0,115 |
   | 1 × 0,5, pendiente 0,01 | 0,120 | 0,106 | 0,106 |
   | 1 × 0,5, pendiente 0,05 | 0,120 | 0,064 | 0,064 |
   | 1 × 0,5, pendiente 0,1 | 0,120 | 0,060 | 0,051 |
   | 1 × 1, pendiente 0,02, 1.100 L/s | 0,880 | 0,636 | 0,635 |
   | 1 × 1, pendiente 0,05, 1.800 L/s | 1,116 (rebosa) | 0,709 (rebosa) | 0,653 (salpica) |

   También dejan de fallar casos de la lista de fallos conocidos de la 034 (`TheKnownFailures_StillFail` avisa). **Aún no vale tal cual**: en un caso de `ChannelNarrowTests` una celda llegó a −14 unidades, y el Courant pasa de 1 en más casos que hoy. La causa probable del negativo es que las caras sin canal siguen pudiendo sacar un cuarto cada una `[sin comprobar]`. Falta cerrarlo y llevarlo a la GPU, y pide nota a ADR-0020 D1. Cerraría también la 050.
2. **Contar la velocidad con un tope de subpasos** en `data/water/core` (por ejemplo, 280). Arregla las acequias suaves; las empinadas y los escalones siguen llenándose de más. Necesita un dato nuevo en el resumen (GPU, guardado y hash) y nota a D4.
3. **Contar la velocidad sin tope.** Correcto siempre, con el coste de arriba.
4. **Dejarlo como está.** La acequia lleva su caudal, pero va más llena y rebosa antes.

## Solución
- **Reparto:** cada cara con canal puede sacar 1/n del agua que hay **en la zanja** más un cuarto de la que haya **por encima del terreno**. n son las caras de la celda por las que pasa agua por un canal: no cuentan las compuertas cerradas ni las del borde del mapa; sí los extremos abiertos.
- **La celda en −14 unidades:** la causa era la prevista. Las caras sin canal seguían sacando un cuarto de toda el agua, por inercia y difusión θ, aunque estuviera bajo el terreno. Ahora solo sacan un cuarto de la que está por encima. La suma de las cuatro nunca pasa de lo que tiene la celda, así que no puede haber negativos. Reintroducir el defecto hace caer los dos tests de `DitchShareTests` (−941 y −1.000 unidades).
- **Con todas las compuertas cerradas** (n = 0; revisión previa, m2) el agua de la zanja se queda en ella. Antes, esa celda volvía a la regla vieja y sacaba por encima un cuarto de toda su agua.
- **Al asomar sobre el terreno** la opción escrita volvía de golpe a un cuarto, y la acequia de 1 × 1 llena rebosaba 34 m³. Repartir por tramos quita el salto: 10 L. Mientras el agua va bajo el terreno es igual que lo aprobado. `[PREGUNTA: aplicada la recomendada: repartir por tramos]`
- **GPU:** n va en los tres bits libres del registro de la celda (bits 29 a 31 de la palabra de los largos). Sin memoria nueva.

## Nota propuesta para ADR-0020
> ### 2026-12-31: las caras con canal se reparten el agua de la zanja (D1 y D3). Decisión del usuario; sin cambiar el texto anterior
>
> Fuente: obras-hidraulicas 054.
> - **D1, tope del donante.** Una cara con canal saca en un subpaso, como mucho, 1/n del agua que hay en la zanja de su celda más un cuarto de la que está por encima del terreno. n son sus caras con canal por las que pasa agua: ni compuertas cerradas ni caras del borde del mapa. Una cara sin canal saca como mucho un cuarto de la que está por encima del terreno. Si n es 0, el agua de la zanja no sale. Sustituye, solo en las celdas con zanja, al cuarto de toda el agua. Las cuatro caras nunca sacan más de lo que hay.
> - **D3, registro.** n va en los bits 29 a 31 de la palabra de los largos. Sin memoria nueva.
> - **Motivo.** El cuarto frenaba el agua y la acequia inclinada iba entre un 18 y un 66 % más llena (pendientes 0,01 y 0,02, paso de 60 s). Ahora, ± 5 %, sin añadir subpasos ni coste medible.
> - **Límite.** SCp sigue sin contar la velocidad. Por encima de media cara por subpaso, el tope vuelve a frenar: a pendiente 0,05, con la acequia como única agua honda del mapa, va entre un 28 y un 41 % más llena (antes, entre un 104 y un 126 %).

## Lo que queda
- **Pendiente 0,05 con pocos subpasos.** Si la acequia es lo único hondo del mapa, el planificador da 27 a 60 subpasos por paso y va entre un 28 y un 41 % más llena (antes, 104–126 %). Con los 170 del valle, bien. Medido solo a 0°; a 45°, con caras más cortas, no se ha medido. Arreglarlo del todo pide subpasos (opciones 2 y 3, descartadas). **Destino:** la pregunta de la 050.
- **Courant.** Contando la velocidad del agua pasa de 1 en 50 de los 120 casos de la 034 (antes, 44), y en 25 también después de los 10 primeros segundos (antes, 1), hasta 1,23. Ninguno tiembla ni pierde caudal, altura o masa. Van en `ChannelNarrowFailures`, sin aflojar el criterio. `[PREGUNTA: aplicada la recomendada: aceptarlo, porque el esquema no lleva término de advección y su límite es el de la onda]`
- **Caras cortas (048).** Con 10 caras, el mínimo de 1 m quita un 5,29 % y el límite del test era 5 %. Es la diferencia que la 048 ya midió con 4 veces más subpasos (−5,3 %); el cuarto la tapaba. `[PREGUNTA: aplicada la recomendada: el límite del test pasa a 5,5 %; el mínimo de 1 m no cambia]`

## Coste del arreglo
Antes es `5eec28d88`; después, `d941c827a`. Otra sesión compilaba a la vez.

| Medida | Antes | Después |
|---|---|---|
| GPU, 4 km sin acequias (S-7d), ms por subpaso | 1,18 | 1,21 |
| GPU, 200 acequias | 1,19 | 1,22 |
| GPU, 2.000 acequias (frente a sin acequias) | 1,25 (+6 %) | 1,28 (+6 %) |
| GPU, valle con una acequia de 1 m llena, 170 subpasos, ms por paso | 23,2 | 22,5 |
| Gemela, 256 × 256 celdas, 1 hilo, acequia cada 16 filas, ms por subpaso | 8,21–8,27 | 8,23–8,36 |
| Gemela, acequia cada 4 filas | 11,10–11,35 | 11,32–11,43 |

En la GPU el mapa sin acequias, que no ejecuta el código nuevo, sube lo mismo: es ruido. En la gemela, alrededor de un 1 %.

## Archivos
Producción: 9, por encima del límite de 6 (los 9 archivos están consultados al usuario): el arreglo va a la vez en la gemela y en la GPU, unas 120 líneas en total. Con cambio de comportamiento, 5: `FaceMoves.cs`, `ChannelFlux.cs`, `DitchCells.cs`, `GpuChannelRecords.cs` y `water_step.glsl`; de apoyo, `SurfaceFlux.cs` (el dato del reparto), `DitchLevel.cs` y `water_ditch.glsl` (la capacidad de la zanja, sacada a su función), y un comentario en `WaterKernelCoefficients.cs`.
Tests: `DitchShareTests.cs` y `SubstepSpeedTests.cs` (nuevos), los de canales de `tests/Simulation.Tests/Water/` y el arnés.

## Qué cambia en el hash
Nada sin acequias. Con ellas, sí.

## Dependencias
- Se solapa con: 050, que queda casi cerrada.

## Evidencias
**Fallo inicial** (`5eec28d88`, firmas sin comportamiento; `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~DitchShareTests|…"`): 17 de 96 fallan. Los de la 031, `Assert.InRange() Range: (0,108 - 0,132) Actual: 0,106`; el reparto, `Assert.Equal() Expected: 2000 Actual: 1000`; la fuga sobre el terreno, `Expected: 0 Actual: -0,125`; las alturas a 0,01, 0,02 y 0,05, `Assert.All() 6 out of 6 items … did not pass` (18 a 126 % de más). GPU, con la gemela hecha y el sombreador sin tocar: `channel-water-shares` FAIL, `IoU 0,84940, 5620 units apart in a cell`.
**Verde final**:
- Rápidas de `TheGrass.sln`: 3.975 + 12.276 pasan, 1 omitido (de caminos). Lentas en Release: `Water`, todas pasan salvo 4 teorías omitidas de casos conocidos (`ChannelNarrowFailures`); `Session`, `SimCli` y `HydraulicWorks`, 69 pasan.
- Arnés de GPU: todos los casos de canales y de superficie, PASS (`surface-no-compute` pide otro renderizador y no se ha pasado). En `channel-water-river` una celda del borde, a 2 unidades de diferencia, caía a cada lado del umbral de 5 cm (IoU 0,991): ahora cuenta desde medio centímetro, como otros casos, y da 1,00000.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `53c88b320adbd892` y 24:00 `0c6d60f624eafa2c`, sin cambios.

**Arreglo de m2 de la revisión previa** (n = 0):
- **Fallo inicial:** `WaterUnderTheGround_StaysBetweenShutGates`, `Assert.Equal() Expected: 2000 Actual: 1000`. GPU, con la gemela hecha y el sombreador sin tocar: `channel-water-shares-shut` FAIL, `2820 units apart in a cell`; `channel-water-shares`, `972`.
- **Verde final:** `Water` en Release, rápidas y lentas, 1.103 pasan y 4 omitidos (los conocidos); arnés, 58 casos de canales y superficie, PASS (sin los de coste ni `surface-no-compute`). Rápidas de `TheGrass.sln`: 3.975 + 12.277 pasan, 1 omitido. SimCli `--seed 1 --days 1` con río: `53c88b320adbd892` y `0c6d60f624eafa2c`, sin cambios ni violaciones de conservación. Sin repetir las lentas de `Session`, `SimCli` y `HydraulicWorks`: quedan para la batería de la principal.

| Matriz de la 034 (120 casos) | Antes | Después |
|---|---|---|
| Altura fuera de ± 10 % de la curva | 20 | 0 |
| Llegada tarde (± 15 %) | 18 | 4 |
| Agua fuera o caudal fuera de ± 5 % | 6 (hasta 300 m³) | 2 (10 y 98 L) |
| Tiemblan, pierden masa o tienen celdas negativas | 0 | 0 |

## Revisión de código
Sin revisión propia: la sesión va sin subagentes. Revisión independiente: `previa-r1238-031-032.md` (r1257), 0 serios, 0 medios y 2 menores, m1 (destino en la pregunta de la 050) y m2 (`8017f8d58`), ya arreglados; falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
