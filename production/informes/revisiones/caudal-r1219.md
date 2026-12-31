# Caudal del río a 0,06 m³/s reales: qué cambia y qué textos quedan desfasados

Sesión r1219-caudal (2026-12-31). Decisión del usuario tras `docs/30-investigacion/muro-en-el-rio-2026-12-31.md`. Nada aprobado se ha tocado.
**[medido]**: gemela en CPU, valle `development` entero, caudal constante hasta régimen. **[cálculo]**: Manning (2 m, n 0,035, pendiente 0,00085), que acierta lo medido a 1 cm.

**Datos** (`hydrology.jsonc`): 0,009855 / 0,0009855 / 0,003285 / 0,0049275; × 6,0875 = 0,0600 / 0,0060 / 0,0200 / 0,0300 m³/s. Con otro `dias_por_estacion` el caudal real cambia (con 90 días, 0,010).

## 1. Qué cambia

| | Caudal real | Calado (mediana) | Orilla sobre el agua | Fuera del cauce > 1 cm |
|---|---|---|---|---|
| Primavera, antes | 0,365 | 41 cm [medido] | unos 9 cm | 2,9 ha mojadas con el cauce |
| **Primavera** | 0,060 | **14 cm** [medido] | 36 cm | 0 |
| **Verano** | 0,006 | **3,5 cm** (máx. 4,1) [medido] | 46 cm | 0 |
| Otoño / invierno | 0,020 / 0,030 | 7 / 9 cm [cálculo] | 43 / 41 cm | 0 |
| **Crecida** (factor 4) | 0,099 | **19 cm** [medido] | 31 cm | 0,01 ha |
| Crecida con factor 10 (tope del rango), o año húmedo con 4 | 0,159 | 25 cm [medido con 10] | 25 cm | 0,09 ha |

- **Asentamiento:** deja 11 cm (antes 35); el régimen llega antes de 12 h de juego.
- **Acequias:** toma la que baja de la superficie del río: **más de 36 cm de hondo en primavera y de 46 en verano**; en pasos de 10 cm, 40 y 50. La de 0,3 no toma ni en crecida. Con orilla de 0,5 m, la de 0,4 solo toma en primavera (en otoño e invierno hacen falta más de 43 y 41 cm) [cálculo]. La de 0,5 (CA-50) sigue tomando: 19 cm al final a los 230 pasos. CA-49 no usa el río: igual.
- **Muro, zanja y cancelación** (`Terraforming`): siguen en verde.
- **Hash (semilla 1, con río):** día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`; `data_hash` `680997d75771…` (con los dos mínimos de §4 y la primera lámina publicada al asentar, historia 055; antes de ella, `5a0b7be9894687bc` y `be5d36707f9f0b0f`; solo con el caudal, `1fb1d7715106f1b8` y `b8fc5e37be6a796c`). Las líneas base de 10 y 30 días caducan. No se ha pasado soak: renovarlas necesita el OK del usuario.

## 2. Lo que se rompe (sin forzar; decide el usuario)

1. **En verano las reglas dejan de ver el río.** Con 3,5 cm, ninguna celda del cauce llega a los 5 cm de `visible_min_depth_m`. Se sigue pintando (desde 1 cm), pero no cuenta como «Con agua»: **la franja verde de la orilla pasa de 10 m a 0 m cada verano** (`Summer_OnTheRiverLeftAlone_…`; con el caudal anterior no perdía nada) y todo el cauce queda como cortado y con barro. En año seco también se perdería el otoño (4,7 cm [cálculo]).
   - **Resuelto (decisión del usuario, 2026-12-31): `visible_min_depth_m` a 0,02 m y un mínimo propio de las obras de 0,05** (§4, historia 052 de terraformación). Este punto describe lo que pasaba con 0,05.
   - Alternativa: verano real de unos 0,02 m³/s [cálculo] (0,003285 en `data/`, unos 7 cm): rompe la proporción pedida. Con 0,015 (5,9 cm de mediana) se queda justo: el 5 % menos hondo estaría en unos 4,9 cm.
   - O aceptarlo: el río se seca para las plantas cada verano y la presa pasa a ser imprescindible.
2. **La crecida ya no sale del cauce,** en ningún año y ni con el factor al tope: para llenarlo haría falta un factor de unos 48. Contradice «se extiende por el lecho de grava» y «el pico inunda la llanura cada año». A cambio, F6 y CA-18c (rellano de inicio) quedan con más margen.
   - **[PREGUNTA] Recomendada: aceptarlo por ahora** y decidir el pico en la pregunta 2 de hidrología.
3. **Llenar una presa cuesta unas seis veces más** [cálculo]. El río trae 5.184 m³ por día de juego en primavera (antes unos 31.500). El embalse de lado a lado de `muro-en-el-rio-2026-12-31.md` (75.000 m³) pasa de 2,4 días a unos 14,5: casi toda la primavera de 15 días. En verano entran 518 m³ al día. Pesa sobre la presa, parte de la meta del MVP y salida propuesta en el punto 1.
4. **Condición para hidrología 033a (montar el suelo): el río puede no cruzar el mapa en verano ni en otoño** [cálculo]. El cauce (3.798 celdas de grava, 1,5 ha) percola hasta 0,021 m³/s, más que los 0,006 del verano y los 0,020 del otoño; en primavera se llevaría un tercio, y se suma la evaporación. El acuífero devuelve parte, sin medir. Con el caudal anterior el verano (0,037) aún lo superaba. Bajar `visible_min_depth_m` no lo arregla. Hoy no ocurre: el suelo no está montado.
5. **En verano el río tampoco sirve de fuente** [lectura de las especificaciones aprobadas]. Con menos de 5 cm los colonos no pueden beber de él (necesidades, regla 13) ni regar a mano (riego, regla 5), y un shaduf no funciona (obras hidráulicas, caso 11); nada de esto está montado; con 0,02 m, ya aplicado, sí serviría. Hoy ya, el cauce deja de contar como «bajo agua» para excavar y para los montones que ya están en él (uno automático no nace ahí: §4), y cruzarlo no frena.

## 3. Textos desfasados por el caudal y propuesta

| Documento | Dice | Propuesto |
|---|---|---|
| `hidrologia/especificacion.md:52` | «unos días crece y se extiende por el lecho de grava» | «unos días crece dentro de su cauce» (si se acepta §2.2) |
| ídem `:198` (F1) | «0,006 m³/s por día natural, es decir, 518,4 m³ […] y unos 3.156 m³ por día de juego» | «0,0009855 m³/s por día natural, es decir, 85,1 m³ […] y unos 518 m³ por día de juego» |
| ídem | «0,06 × 4 = 0,24 m³/s […] 62.208 m³»; «0,384 m³/s (99.532,8 m³)»; «0,12 m³/s (31.104 m³)» | «0,009855 × 4 = 0,0394 m³/s […] 10.218 m³»; «0,0631 m³/s (16.348 m³)»; «0,0197 m³/s (5.109 m³)» |
| ídem | «0,06 × 6,0875 = 0,365 m³/s […] 0,365 + 0,24 = 0,605 m³/s, 1,66 veces» | «0,009855 × 6,0875 = 0,06 m³/s […] 0,06 + 0,039 = 0,099 m³/s, 1,66 veces» |
| ídem `:299` (F5, ejemplo; atrasado desde el 2026-12-23) | «el 38 % del caudal de verano de un año normal (2.592 m³ por día natural)» | «casi 12 veces el caudal de verano de un año normal (85,1 m³ por día natural)» |
| ídem `:352` (caso límite) | «con […] 1,83 m³/s el calado (~0,48 m) queda al límite […] puede desbordarse en una lámina fina cada primavera» | «con 0,06 m³/s el calado es de 14 cm y en la crecida de 19: el río no sale de su cauce de 0,5 m (medido, 2026-12-31)» |
| ídem `:390` (Parámetros) | «0,06 / 0,006 / 0,02 / 0,03 (decisión […] 2026-12-23 […])» | «0,009855 / 0,0009855 / 0,003285 / 0,0049275 (por día natural; decisión del usuario, 2026-12-31: 0,06 / 0,006 / 0,02 / 0,03 ya multiplicados por `factor_calendario` 6,0875)» |
| ídem `:393` (`factor_pico_crecida`) | muy alto: «El pico inunda la llanura cada año»; muy bajo: «Sin crecidas» | añadir «con el caudal del 2026-12-31 no sale del cauce en todo el rango» |
| ídem `:528` (pregunta 17) | «cifras de calado y desborde con el caudal nuevo: pendiente de medir» | «medido el 2026-12-31: 14 cm en primavera, 19 en crecida, sin desborde» |
| `obras-hidraulicas/especificacion.md:214` (caso 1) | «Hoy el río del valle lleva unos 41 cm y una de 0,3 m también toma; bajar su caudal queda pendiente» | «El río lleva 14 cm en primavera y 3,5 en verano (medido, 2026-12-31): toma desde 0,4 m de hondo en primavera y 0,5 en verano; la de 0,3 no» |
| `obras-hidraulicas/pruebas.md:62` (CA-50) | «La mitad "una de 0,3 m no recibe" se retira […] lleva hoy unos 41 cm» | «… de 0,5 m de hondo THEN recibe agua; una de 0,3 m, no» (y su test) |
| ADR-0020 `:468` (nota D4) | «el río lleva unos 41 cm» | «lleva unos 14 cm en primavera (medido el 2026-12-31)» |

- **Siguen valiendo:** CA-05b, CA-05c y CA-30 de hidrología (dan su propio caudal en el GIVEN) y CA-49. ADR-0009 cita 1,83 m³/s como historia: no urge.
- **Sin aprobar, para la principal:** `production/epics/obras-hidraulicas.md:131` (pendiente hecho), `production/epics/vegetacion.md:195` (pregunta 17: los 35 y 9 cm pasan a 14 y 3,5; que la orilla «pierde 0 m en verano» sigue valiendo con el mínimo visible de 0,02: con 0,05 perdía los 10, ver §4), la tabla de `historia-038-zanja-presa-y-verano-seco.md`, `historia-051` (cabecera) y el hash de `.claude/rules/sesiones.md` (`53c88b320adbd892`).

## 4. `visible_min_depth_m` a 0,02 y mínimo propio de las obras: aplicado

**Hecho (historia 052):** el agua cuenta desde 0,02 m; las obras se paran con 0,07 y siguen por debajo de 0,05, como antes. El dato nuevo es `underwater_min_depth_m`, en `data/world/terraforming/`. Lo usan cortes, vaciados, montones y taludes de cierre; nada más cambia de umbral. **Dónde nace un montón automático** sigue el mínimo visible, 0,02 (terraformación, regla 5): en verano no nace dentro del río (historia 054; la 052 lo dejó con 0,05 por error), tampoco el primer día (historia 055). Un corte y un montón puestos con 14 cm se reanudan con 3,5 (test de la raíz, con agua fijada; no repetido en el valle entero).

La tabla es la medida previa, **con un solo mínimo para todo**: es el motivo de separarlos.

Valle `development`, mismo río con los dos valores: un día y medio a 0,06 m³/s, y después 0,006 fijo (sin crecida). Seis cortes y tres montones puestos en el cauce en primavera, y otros tantos en verano. Prueba temporal, no guardada en el repositorio.

| [medido] | 0,05 para todo | 0,02 para todo |
|---|---|---|
| Franja verde de la orilla al final del verano | 0 m | **10 m** (no pierde nada) |
| Celdas del cauce «Con agua» en verano (35 mm de mediana) | casi ninguna | 3.733 de 3.736 |
| Cortes encargados en primavera, parados bajo agua, tras 2,5 días de verano | **0 de 6**: se acaban los seis | **5 de 6 siguen parados** |
| Montones puestos en primavera, tras 1,5 días de verano | secos los 3 | **los 3 siguen con agua** |
| Cortes y montones puestos ya en verano | se acaban; secos | se acaban; secos |
| Celdas mojadas de más fuera del cauce (2-5 cm) | — | 3 en primavera, 35 en crecida |
| Zanja desde el río, su cancelación, muro en el río, zanja aislada | en verde | en verde |

- **Lo que se habría notado mal con un solo mínimo:** un corte se para con 2 cm más que él y solo sigue cuando todas sus celdas bajan de él. Con 0,02 seguiría por debajo de 2; el río de verano lleva 3,5. **Lo encargado en primavera dentro del cauce no se acabaría en verano, y lo encargado al lado en verano, con la misma agua, se haría al momento.**
- **Caminos** [lectura del código]: `WearLayer` y `SurfaceSlowness` no están montados en la partida; hoy no cambia nada. Cuando lo estén, en verano cruzar el cauce irá al 40 % y no dejará sendero, igual que en primavera. Con lluvia montada, las láminas de 2 a 5 cm también frenarán: hay que medirlo entonces. Construir un vado (caminos, regla 6; sin programar) es obra: debe usar el mínimo de las obras.
- **Acequias:** no leen este valor.

**Pendiente:** la [historia 053](../../stories/terraformacion/historia-053-el-minimo-de-las-obras-con-su-nombre.md) quita del código el nombre «visible» de ese mínimo (no cabía en los 6 archivos de la rama).

### Textos aprobados que hay que cambiar con 0,02

| Documento | Dice | Propuesto |
|---|---|---|
| `hidrologia/especificacion.md:406` | `profundidad_visible_min_m`: 0,05 | 0,02 (decisión del usuario, 2026-12-31) |
| ídem `:516` (pregunta 6) | «`profundidad_visible_min_m` = 50 mm» | «= 20 mm» (la evaporación de verano, 42,6 mm por paso, pasa a doblarla) |
| `caminos/pruebas.md:71` (CA-28) | «0,05 m de agua […] con 0,049 m, crece» | «0,02 m […] con 0,019 m, crece» |
| ídem `:78` (CA-33) | «agua de 0,049, 0,050, 0,500 y 0,501 m» | «agua de 0,019, 0,020, 0,500 y 0,501 m» |
| `herramientas-de-trazado/pruebas.md:154` (CA-43b) | «0,04 m de agua y sobre 0,05 m (… = 0,05)» | «0,01 m de agua y sobre 0,02 m (… = 0,02)» |
| `herramientas-de-trazado/pruebas.md:171` (CA-48b) y `:268` (CA-78f) | «0,04» como celda sin agua visible; «= 0,05» | «0,01»; «= 0,02» |
| Por el mínimo propio: `terraformacion/especificacion.md:115`, `:244` y `:263`, y `pruebas.md:151`, `:152`, `:169` y `:172`; `obras/especificacion.md:101`, `:234` y `:304`, y `pruebas.md:32` y `:33`; `caminos/especificacion.md:124`, y `pruebas.md:207`, `:209` y `:212`; `almacenamiento/especificacion.md:109` y `:385`; `edificios/especificacion.md:353`, y `pruebas.md:52`; `recursos-y-materiales/especificacion.md:428`, y `pruebas.md:63`; `mineria/especificacion.md:100` y `:411`; `recoleccion/especificacion.md:384`, y `pruebas.md:135`; `obras-hidraulicas/pruebas.md:21` | el criterio «bajo agua» sale de `profundidad_visible_min_m` | sale del mínimo de las obras, 0,05, de terraformación (`underwater_min_depth_m`; nombre en español propuesto: `profundidad_bajo_agua_min_m`, también en Parámetros y en el glosario) |

- **No cambia** `terraformacion/especificacion.md:118` (celda libre): ahí el visible es el correcto, y el código ya lo cumple (historia 054).
- **No cambian:** CA-19, CA-24d y CA-24i de terraformación fijan sus 50 mm en el propio test. `mineria/pruebas.md:24` ya decía 0,02 para el agua visible: con el mínimo propio habría que rehacer sus cifras (y CA-12, `:47`).
