# Revisión previa de `sesion/r1219-caudal` (caudal del río a 0,06 m³/s reales)

Fecha: 2026-12-31 · Sesión: r1222-revision-caudal (solo lectura) · Rango: `030c22687`..`8031908b3`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

> **Estas líneas son las del último repaso (r1260, al final).** La primera revisión (r1222) dio CON DEFECTOS con 3 hallazgos, la segunda (r1246) con 1, el M2, y el repaso r1255 con 1, el M3. Los cinco están cerrados.

**Los datos y los tests están bien.** Los tres hallazgos son del informe `caudal-r1219.md`: faltan consecuencias que el usuario necesita para contestar a sus dos preguntas. Se arreglan por la vía corta, sin tocar `data/` ni tests.

## Filtro sin modelo
- `comprobar-premisas` y `validar-docs`: limpios. `comprobar-deuda`: solo TD-120, por carpeta; su disparador no tiene que ver. Sin conflictos con `main`. El commit de test va antes que el de datos.
- Rápidas de `Simulation.Tests`, en **Release**: 12.249 superadas, 0 con error. No se han pasado en Debug ni `Presentation.Tests`: quedan para la batería completa.
- Lentas y afines (río, acequia, zanja, presa, asentamiento, orilla verde, vegetación de partida): todas en verde. `WaterProximityMoistureTests.Evaluate_WholeMap_FitsItsTime` falló una vez por tiempo, con otra sesión en la máquina (mediana 13,9 ms, límite 5); repetido solo, 1,7 ms. La rama no toca ese código.

## Cifras comprobadas

| Afirmación | Resultado |
|---|---|
| Datos × 6,0875 = 0,0600 / 0,0060 / 0,0200 / 0,0300 | Correcta |
| Primavera, 14 cm | **Medida:** mediana 13,9 cm (de 4,9 a 16,5), en régimen tras 720 pasos |
| Verano, 3,5 cm | Cauce de prueba **medido**: 3,8 cm con 1 celda de ancho y 2,5 con 2. Manning: 3,4. No repetida en el valle entero |
| Otoño 7, invierno 9, crecida 19, año húmedo 25; factor 48 para llenar el cauce | Correctas por Manning (7,0 / 9,0 / 18,4 / 24,4; 47,7). Crecida no medida aquí |
| Orilla verde de 10 m a 0 en verano | **Medida**, con 1 y con 2 celdas |
| Acequia de 0,5 m: 19 cm a los 230 pasos | **Medida:** 0,191 m |
| Hash de las 12:00 y las 24:00, y `data_hash` | **Repetidos** con SimCli y río: iguales |
| Ejemplos nuevos de F1 (§3) | Correctos (85,1; 518; 10.218; 16.348; 5.109 m³) |

## Hallazgos

### M1 · medio · faltan tres consecuencias en `caudal-r1219.md` §1 y §2
1. **Llenar una presa cuesta seis veces más.** El río trae 5.184 m³ por día de juego en primavera (antes 31.500). El embalse de lado a lado de `muro-en-el-rio-2026-12-31.md` (75.000 m³) pasa de 2,4 días a unos 14,5: casi toda la primavera de 15 días. En verano entran 518 m³ al día. La presa es parte de la meta del MVP, y el informe la propone como salida en §2.1. [cálculo]
2. **Al montar el suelo (hidrología 033a), el río puede no cruzar el mapa en verano ni en otoño.** El cauce (3.798 celdas de grava, 1,5 ha) percola hasta 0,021 m³/s, más que los 0,006 del verano y los 0,020 del otoño; en primavera se llevaría un tercio. La evaporación se suma. El acuífero devuelve parte: no está medido. Con el caudal anterior el verano (0,037) aún lo superaba. Bajar `visible_min_depth_m` no lo arregla. Hoy no ocurre, porque el suelo no está montado. [cálculo]
3. **En verano el río tampoco sirve de fuente.** El informe solo nombra la orilla, el corte y el barro. Con menos de 5 cm, según las especificaciones aprobadas, los colonos no pueden beber de él (necesidades, regla 13), ni regar a mano (riego, regla 5), ni funciona un shaduf (obras hidráulicas, caso 11). Nada de esto está montado todavía. Además, ya hoy el cauce deja de contar como «bajo agua» para excavar y para los montones, y cruzarlo no frena.

**Arreglo:** añadir los tres puntos a §1 o §2, marcados como cálculo o lectura, y citar el 2 como condición de la 033a.

### m1 · menor · la alternativa de verano de §2.1 se queda justa
`caudal-r1219.md` propone 0,015 m³/s como alternativa a bajar el umbral. Da 5,9 cm de mediana, pero el 5 % menos hondo quedaría en unos 4,9 (misma proporción que 2,9 frente a 3,5): parte del cauce seguiría por debajo de 5 cm. Decirlo, o proponer unos 0,02. [cálculo]

### m2 · menor · faltan dos textos desfasados en §3 y un dato de las acequias
- `hidrologia/especificacion.md:299` (ejemplo de F5): «el 38 % del caudal de verano de un año normal (2.592 m³ por día natural)». Con 85,1 m³, un tramo lleno aporta casi 12 veces ese caudal. Ya estaba atrasado desde el 2026-12-23.
- `production/epics/vegetacion.md:195`: el informe cita la línea por los 35 y 9 cm, pero no que también dice que la orilla «pierde 0 m en verano». Ahora pierde los 10.
- §1, acequias: con orilla de 0,5 m, la de 0,4 solo toma en primavera (en otoño e invierno hacen falta más de 43 y 41 cm). Conviene decirlo.

## Sin más consecuencias en lo pedido
- **Asentamiento inicial:** todas las celdas del cauce y de la charca empiezan visibles, ninguna subida a la fuerza al mínimo. Los 11 cm salen de la fórmula (11,2).
- **Vegetación de partida:** la ribera sale igual; el agua inicial supera los 5 cm y el mapa de especies usa el cauce, no el calado.
- **Pozos:** sin programar. Según su especificación dependen del acuífero, que empieza en un nivel fijo; solo les afectaría lo del punto M1.2.
- **Caminos:** vadeable antes y ahora (límite 0,5 m).
- **Tests nuevos:** el de calado mide lo que dice; los datos exactos los fija `HydrologyParametersTests`.

## Pendiente del usuario (no son hallazgos)
- El verano por debajo de `visible_min_depth_m` y la crecida que ya no desborda.
- Renovar las líneas base del soak (10 y 30 días), que caducan.

---

# Segunda revisión: rama entera, con los mínimos de agua (historia 052)

Fecha: 2026-12-31 · Sesión: r1246-revision-caudal (solo lectura) · Rango: `main...d6ec1f4b8`

## Hallazgos de la primera revisión: los 3 cerrados
- **M1:** las tres consecuencias están en `caudal-r1219.md` §2.3, §2.4 y §2.5. **m1:** §2.1 dice que 0,015 se queda justo y propone 0,02. **m2:** F5 (`:299`), `vegetacion.md:195` y la acequia de 0,4 m, incluidos.

## Hallazgo abierto

### M2 · medio · en verano, la tierra excavada puede amontonarse dentro del río
- **Dónde:** `src/Simulation/World/Terraforming/StockpileSurplus.cs:224-227` (`IsFree`), con el valor de `src/Simulation/Session/SessionTerraforming.cs:157`.
- **Criterio incumplido:** terraformación, regla 5 («Celda libre y agua visible», decisión del usuario, 2026-11-26) y CA-24i: una celda es libre si su lámina no llega a `profundidad_visible_min_m`, que ahora es 0,02. El código usa el mínimo de las obras, 0,05.
- **Escenario** (por lectura; no reproducido en partida): en verano el río lleva unos 3,5 cm y se ve. Se cava junto a él o en su cauce, sin acopio con sitio. Una celda del río con 35 mm cuenta como libre y, si es la más cercana, el acopio automático nace en el agua. En primavera, con 14 cm, queda con agua y su tierra no se puede usar. Antes de la rama no pasaba: el mínimo era el mismo 0,05, pero el río de verano llevaba unos 9 cm (estimado).
- **Por qué no lo ven los tests:** el de CA-24i (`StockpileSurplusTests`) usa un solo mínimo de 50 mm para las dos cosas.
- **Arreglo:** que `IsFree` compare con el mínimo visible de hidrología; parar y reanudar las obras sigue con 0,05. Test antes: con 20 y 35 mm la celda no es libre, con 19 sí. Es un archivo de producción más (7 en la rama): lo autoriza la principal o va en una historia de arreglo en la misma rama.
- **Textos que lo dan por bueno y cambian con el arreglo:** historia 052 («también dónde nace uno automático»), `caudal-r1219.md` §4 (quitar `terraformacion/especificacion.md:118` de la tabla) e historia 053 (CA-H053-2 no debe quitar el nombre «visible» a este uso).
- Si el usuario prefiere 0,05 también aquí, es un cambio de su decisión de 2026-11-26: hay que preguntárselo.

## Comprobado
| Qué | Resultado |
|---|---|
| Decisiones: primavera 0,06 (0,009855 × 6,0875), visible 0,02, obras 0,05 | Correctas en `data/` |
| Quién lee el mínimo de las obras | Cortes, vaciados, montones y taludes de cierre; entran con 70 mm y salen por debajo de 50. Solo sobra M2 |
| Quién lee el visible | Estados del agua, asentamiento y suelo. Sin cambios de código |
| Build en Release | 0 avisos, 0 errores |
| Rápidas en Release | 12.258 de simulación y 3.823 de presentación pasan, 0 fallan |
| Lentas de `Terraforming`, `Content`, `Session`, `Water`, `Vegetation` y `SimCli` | 587 pasan, 0 fallan, 5 omitidas (también las dos de coste que fallaron a la sesión por carga) |
| SimCli con río, `--seed 1`, 1 día | `5a0b7be9894687bc` y `be5d36707f9f0b0f`, iguales a los declarados; sin violaciones de conservación |
| `comprobar-premisas`, `validar-docs`, `comprobar-historia` (052) | Limpios |
| `comprobar-deuda` | Ninguna EXACTA |
| Test antes que implementación | Sí: `91c2e150d` y luego `dbbf88a9c` |
| Fusión con `main` | Sin conflictos de texto. No compilada; `main` no añade usos de los tipos cambiados |

No pasado: rápidas en Debug (batería de la principal), soak y `comprobar-antes-de-revisar` (usings sin uso).

## Para la principal (no son hallazgos)
- **`caudal-r1219.md` §3 está atrasado en un punto:** dice que la orilla «ahora pierde los 10» en `vegetacion.md:195`. Con 0,02 no pierde nada (§4). No copiarlo tal cual.
- **A la tabla de textos de §4 le faltan** los que también usan el criterio «bajo agua»: `terraformacion/pruebas.md:151`, `:152`, `:169` y `:172`; `obras/pruebas.md:32` y `:33`; `edificios/pruebas.md:52`; `caminos/pruebas.md:207`, `:209` y `:212`; `recoleccion/pruebas.md:135`; `recursos-y-materiales/especificacion.md:428` y `pruebas.md:63`.
- Faltan la 052 y la 053 en la tabla de `production/epics/terraformacion.md`.
- El hash de `.claude/rules/sesiones.md` y las líneas base del soak caducan; renovarlas necesita el OK del usuario.

---

# Repaso del arreglo de M2 (historia 054)

Fecha: 2026-12-31 · Sesión: r1255-repaso-caudal (solo lectura) · Rango: `d6ec1f4b8..b9766cda5` (3 commits)

## M2: cerrado
- `StockpileSurplus.IsFree` compara con el mínimo visible de hidrología (0,02), que entra por `SurplusGround.VisibleDepthMm`; es el único sitio que elige la celda. Parar y reanudar las obras sigue con 0,05.
- El test va antes (`c2316654a`, luego `1a060e3a9`) y prueba 19, 20 y 35 mm con los datos reales. CA-24i usa ya dos mínimos distintos (50 y 80 mm).
- Corregidos los textos que daban por bueno el error (052, 053 y `caudal-r1219.md` §2.5, §3 y §4) y añadidos los que faltaban en la tabla de §4.

## Hallazgo abierto

### M3 · medio · el primer día, la tierra excavada aún puede amontonarse dentro del río
- **Dónde:** `src/Simulation/Session/SessionTerraformingPorts.cs:108-109` (`PublishedStockpileWater.DepthMm`), que lee `IsFree`.
- **Causa:** sin lámina publicada, devuelve 0 en todas las celdas. La primera se pide al cerrar el día 1 (`WaterProcesses.cs`, `PublishProcess`) y llega R pasos después. Un acopio en un trozo con agua la adelanta, pero hace falta tener uno. El asentamiento calcula la foto del río (`SessionWaterSettlement.cs:21`) y solo la usa para los estados de celda: no la publica.
- **Criterio incumplido:** terraformación, regla 5 («Celda libre y agua visible»), la misma de M2.
- **Escenario** (por lectura; no reproducido en partida): partida nueva, día 1 entre las 6:00 y las 24:00, sin acopios. Se cava en el río o en su orilla: todas las celdas cuentan como secas y el montón puede nacer en el río, con 14 cm. Al publicarse la lámina queda con agua y su tierra no se puede usar.
- **Por qué no lo ven los tests:** el nuevo coloca antes un acopio en agua para que se pida la lámina, y lo dice en su comentario.
- **Origen:** anterior a la rama (montaje 020a, «0 hasta que haya una»); el caudal no lo cambia. Entra porque un jugador lo notaría y la regla del 2026-12-24 pide arreglar lo que encuentre el revisor.
- **Arreglo propuesto:** que el asentamiento publique su foto como primera lámina (`SessionWaterSettlement.cs` y `WaterPublication.cs`). Test antes: partida recién creada, corte junto al río sin acopios, y el montón nace en una celda sin agua visible. La lámina entra en el estado, así que cambia el hash de las 12:00. Son 2 archivos de producción más (9 en la rama): lo autoriza la principal o va en una historia de arreglo.

## Comprobado sobre `b9766cda5`
| Qué | Resultado |
|---|---|
| Tests en Release, rápidos y lentos: `Terraforming` y `HydrologyParameters`; resto de `Session` | 1.399 y 281 pasan, 0 fallan |
| SimCli con río, `--seed 1`, 1 día | `5a0b7be9894687bc` y `be5d36707f9f0b0f`, los declarados; sin violaciones de conservación |
| `comprobar-premisas`, `validar-docs`, `comprobar-historia` (054) | Limpios |
| `comprobar-deuda` | Una EXACTA, TD-503 (horas de preparar acopios); espera a la historia de obras, no se cumple aquí |
| Fusión con `main` | Sin conflictos de texto; no compilada |

No pasado: rápidas de la solución entera (la sesión las declara en verde sobre `1a060e3a9`; después solo hay documentos), Debug, soak y `comprobar-antes-de-revisar`.

Para la principal: falta también la 054, con la 052 y la 053, en la tabla de `production/epics/terraformacion.md`.

---

# Repaso del arreglo de M3 (historia 055)

Fecha: 2026-12-31 · Sesión: r1260-repaso-caudal (solo lectura) · Rango: `b9766cda5..8fe80603d` (6 commits)

## M3: cerrado
- El asentamiento publica su foto como primera lámina, con paso 0 (`SessionWaterSettlement.cs:21-22`, `WaterPublication.PublishFirst`). Es la misma foto que ya usaban los estados de celda.
- `PublishedStockpileWater.DepthMm` la lee desde el primer paso. Con ella, el día 1 el montón automático no nace en el río, un corte bajo el río espera y un acopio puesto en el cauce consta como mojado.
- Quien más lee la lámina la admite: el cierre del día exige la de su propio paso y la pide como antes, y el registro de diagnóstico ya preveía una del paso 0. Entra en el guardado y en el hash sin cambiar el formato.
- Una partida sin río sigue sin lámina hasta el primer cierre: no tiene agua inicial que mostrar.
- Los tests van antes (`e4e6fd89e` y `8b922a4c1`, luego `f2de0101e`); la ficha anota la aserción que falla. No he repetido el rojo.

Sin hallazgos nuevos.

## Comprobado sobre `8fe80603d`
| Qué | Resultado |
|---|---|
| Tests en Release, rápidos y lentos: `Session`, `Terraforming`, `WaterPublication`, `WaterDiagnostics` y `ValleyRiverDepth` | 1.473 pasan, 0 fallan |
| SimCli con río, `--seed 1`, 1 día | 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0` y `data_hash` `680997d75771…`, los declarados; sin rechazos ni violaciones de conservación |
| `comprobar-premisas`, `validar-docs`, `comprobar-historia` (055) | Limpios |
| `comprobar-deuda` (los 2 archivos de producción) | Ninguna EXACTA |
| Fusión con `main` y con `sesion/r1238-031-032` (`461879cff`) | Sin conflictos de texto; no compiladas |

No pasado: rápidas de la solución entera (la sesión las declara en verde sobre `f2de0101e`; después solo hay documentos y un `using` de tests), resto de lentas de `Water`, Debug, soak y `comprobar-antes-de-revisar`.

Para la principal:
- Faltan la 052, la 053, la 054 y la 055 en la tabla de `production/epics/terraformacion.md`.
- El hash de las 12:00 vuelve a cambiar: el de `.claude/rules/sesiones.md` y las líneas base del soak siguen caducados, y renovarlas necesita el OK del usuario.
