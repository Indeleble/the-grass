---
titulo: Un muro que corta el río — qué pasa, por qué y qué opciones hay
sistema: transversal
estado: borrador
fecha: 2026-12-31
relacionados: [docs/10-sistemas/agua/hidrologia/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md, production/epics/hidrologia.md]
---

# Un muro que corta el río

Etiquetas: **[medido]** gemela en CPU montada como en la partida (semilla `development`, mapa completo) y orden real de muro; **[recorte]** misma gemela sobre un trozo de 384 × 1.024 m con el terreno de la partida, muro puesto en el fondo; **[cálculo]** cuenta hecha aquí; **[código]** leído en `55e03ca57`. No se decide nada.

## 1. Respuesta corta

1. **El agua sí rodea el muro, y pasa toda.** A las 6 horas de juego ya pasa el 99 % del caudal por los dos extremos, y después apenas se acumula más. **[medido]**
2. **Parece que inunda porque el fondo del valle es plano de lado a lado.** Fuera del cauce no hay otro surco: el agua se extiende en una lámina de 1 a 6 cm por los unos 120 m de fondo (unas 2 ha junto al muro) y vuelve al cauce entre 200 y 400 m más abajo. El juego pinta el agua desde 1 cm (`drawn_min_depth_m`).
3. **El río lleva seis veces más de lo que se creía:** 0,365 m³/s, no 0,06, por el `factor_calendario`. De ahí los 41 cm.
4. **En la crecida (días 4 a 6 de la primera primavera) el río se desborda sin ningún muro:** 14 ha con más de 1 cm a las 6 horas. Si la prueba cayó en esos días, casi todo lo que se vio no era del muro.
5. **No hay pérdidas:** ni infiltración ni evaporación. El agua solo sale por el final del mapa.

## 2. El sitio [medido]

- Muro en (2081, 2001), el tramo de cauce más cercano al centro del mapa. Allí el cauce corre recto hacia +z.
- **Perfil en el muro:** cauce de 1 celda (2 m) de ancho y 0,5 m de hondo (fondo 3,194; orilla 3,694). La orilla es **plana al milímetro** desde −60 hasta +50 m. A −70 m sube a 4,13 y a +70 m, a 6,28.
- **Pendientes:** cauce, 0,00085 (de 5,385 a 1,001 m en 5.130 m). Lecho seco, 0,0011 a lo largo del valle y 0 hacia los lados.
- Ancho medio del cauce: 2,9 m por área, pero en los tramos rectos el agua solo tiene 2 m.

## 3. Con y sin muro

### Caudal base, 0,365 m³/s [medido]
Coronación 1 m sobre la orilla. Nivel del agua en metros; entre paréntesis, calado en el cauce.

| | Sin muro | 1× (3 m) | 3× (9 m) | 10× (30 m) |
|---|---|---|---|---|
| Hora de la medida | día 0,25 | día 2,5 | día 0,25 | día 2,5 |
| Nivel 6 m aguas arriba | 3,552 (0,35) | 3,755 (0,56) | 3,757 (0,56) | 3,764 (0,56) |
| Nivel 6 m aguas abajo | 3,537 (0,35) | 3,490 (0,30) | 3,485 (0,30) | 3,478 (0,29) |
| Caudal por los extremos / sobre el muro | — | 0,365 / 0 | 0,363 / 0 | 0,365 / 0 |
| Mojado > 1 cm en todo el mapa | 2,9 ha | 4,7 ha | 4,8 ha | 5,0 ha |
| De ello, ≥ 5 cm | 1,73 ha | 1,73 ha | 1,73 ha | 1,77 ha |
| Agua en el mapa | 8.437 m³ | 9.254 m³ | 8.942 m³ | 9.362 m³ |

- **El largo del muro casi no importa:** entre 3 y 30 m el nivel cambia 9 mm. Manda el ancho del valle.
- El remanso sube 20 cm el agua junto al muro y se nota hasta unos 300 m aguas arriba.
- **Por tiempos (30 m):** 9.026 m³ a las 6 h, 9.333 el día 1 y 9.362 el día 2,5, con variación 0 y salida igual a la entrada (7.889 m³ cada 6 h). El balance cuadra a la unidad.

### Crecida, 0,605 m³/s, a las 6 horas de empezar [medido]

| | Sin muro | 3× (9 m) | 10× (30 m) |
|---|---|---|---|
| Nivel 6 m aguas arriba | 3,617 | 3,764 | 3,772 |
| Mojado > 1 cm en todo el mapa | **14,4 ha** | 16,1 ha | 16,2 ha |
| Agua en el mapa | 12.081 m³ | 12.634 m³ | 12.729 m³ |

- El cauce lleno hasta la orilla lleva unos 0,53 m³/s **[cálculo]**: la crecida no cabe. La especificación de hidrología ya acepta un desborde en lámina fina cada primavera.
- A las 6 horas aún no era régimen. Con el muro de 30 m, a las 18 h salían 0,579 de los 0,605 m³/s, con 16.055 m³ en el mapa.
- **Al acabar, la lámina se va sola:** tras 3 h de crecida sin muro, 6 h después lo mojado vuelve a 2,9 ha.

### Otros casos [recorte]
El recorte da los mismos niveles junto al muro que el mapa completo (diferencia ≤ 1 mm).

- **Muro a ras de orilla** (0,5 m sobre el fondo): el 37 % pasa por encima y el resto lo rodea; el nivel solo baja 1 cm.
- **Caudal 0,06 m³/s, muro 1 m:** también rodea, pero moja unas 0,1 ha fuera del cauce, no 1,9. A las 18 h salía el 81 % de lo que entraba.
- **Muro de lado a lado del valle:** no rodea; sube 0,37 m sobre la orilla en 18 h y no sale nada. Con la coronación 1 m sobre la orilla necesita 224 m de largo y embalsa 75.000 m³ y 22 ha, hasta 1,36 km aguas arriba, en 2,4 días; luego rebosa **[cálculo sobre el terreno]**.

### ¿Hay alguna cara que lo impida?
**No.** `ClosedFaces.CloseAround` cierra las cuatro caras de cada celda de muro, pero solo para la **humedad lateral del suelo**, que en la partida ni siquiera corre (§5); la lámina no lo consulta **[código]**. A la lámina la para la altura del fondo de las celdas de muro. Las celdas contiguas a los dos extremos llevan agua desde la primera hora, casi por igual **[medido]**. El muro en diagonal no se ha medido.

## 4. Por qué 41 cm y no 2 a 10

- `RiverInflow` multiplica el caudal base por `factor_calendario` = 6,0875 (15 días por estación): 0,06 × 6,0875 = **0,365 m³/s**. Es lo que manda la especificación (F1 y regla 17), no un error. **[código]**
- Con 2 m de ancho, n = 0,035 y pendiente 0,00085, Manning da 0,40 m; se mide una mediana de 0,41. **Cuadra.**
- Con 0,06 m³/s la gemela da **14 cm**. La previsión de 2 a 10 cm de `toma-y-tamano-de-acequias-2026-12-29.md` no parece contar con el factor. Su conclusión de que con 0,3 m de hondo ninguna acequia toma del río no vale para la primavera: hay que rehacerla. En verano (0,0365 m³/s) salen unos 10 cm **[cálculo]**.
- El asentamiento deja 35 cm porque reparte el caudal en 2,9 m de ancho medio. Por eso el río sube unos 6 cm en las primeras horas de cada partida.
- **La salida del mapa funciona:** saca lo que entra (0,3652 de 0,3653). Cerca de ella el agua baja (13 cm a 3 m, 41 a 500 m), lo normal en una caída libre.

## 5. Pérdidas de hoy y superficie que absorbería el río

**Hoy: cero.** La partida declara ausentes `climate`, `soil` y `soil_moisture`. El suelo está programado en la gemela, pero montarlo es la historia 033a (y la 039e para la GPU), las dos bloqueadas **[código]**. La evaporación provisional aprobada el 2026-12-24 tampoco está en `data/`.

Superficie mojada necesaria para absorber 0,365 m³/s, con `data/world/substrates` × 6,0875 **[cálculo]**:

| Sustrato | Mientras el suelo se llena (infiltración) | Con el suelo lleno (percolación) |
|---|---|---|
| Grava / arena | 1,0 ha / 1,7 ha | 26 ha / 35 ha |
| Limo / arcilla | 10 ha / 52 ha | 104 ha / 518 ha |

- El cauce es todo grava (1,5 ha) y el fondo del valle junto al muro parece serlo también. **Al principio la lámina desaparecería entera,** pero 2 ha de grava retienen solo unos 840 m³ por metro de espesor: unos 40 minutos de río. Después, el cauce percola 0,021 m³/s, el 6 % del río.
- Evaporación de primavera (4 mm por día natural) sobre 5 ha: 0,014 m³/s, el 4 %.
- **Montar el suelo secará charcos y láminas finas, pero no evitará que un muro desborde el río.**

## 6. Qué es física correcta y qué es defecto

**Correcto:** rodear en lámina ancha, que el largo del muro casi no cuente, el remanso, los 41 cm, el desborde en crecida y el embalse de un muro de lado a lado.

**Defecto o falta:**
1. **Sin pérdidas,** ningún charco se seca. Falta conocida, con historias bloqueadas.
2. **1,2 ha mojadas (1 a 5 cm) en la cabecera del mapa, siempre y sin muro.** Todo el río entra por **una sola celda**; es la causa probable, sin comprobar.
3. **Fondo de valle liso al milímetro:** sale así de la generación, pero le quita al agua cualquier camino preferente.
4. **Calado del asentamiento (35 cm) distinto del de régimen (41 cm).** Menor.
5. **La previsión de 2 a 10 cm,** que usa el documento de la toma de las acequias.

## 7. Opciones (sin decidir)

| | Opción | Qué cambia para el jugador | Coste y riesgo |
|---|---|---|---|
| A | Dejarlo como está | Un muro corto sigue desbordando el valle | Ninguno |
| B | Bajar el caudal en `data/` | Menos calado; la crecida puede caber; el muro moja mucho menos | Pequeño; cambia hash y soak; afecta a acequias y vegetación |
| C | Dar al lecho caída hacia el cauce, o surcos secos | El agua rodearía por un camino estrecho: lo que el usuario esperaba | Medio-grande; cambia todos los valles; el relieve está aparcado |
| D | Montar suelo y evaporación (033a, 039e) | Los charcos se secan; el desborde sigue | Grande; ya previsto |
| E | Repartir la entrada en el ancho del cauce | Quitaría las 1,2 ha de la cabecera, si esa es la causa | Pequeño; cambia el hash |
| F | No pintar láminas de menos de 3–5 cm | La inundación casi no se ve | Pequeño, solo presentación; oculta agua que existe |

## 8. Lo que no se ha podido medir

- **Días 5 y 20 con muro.** 20 días habrían sido varias horas por caso. Fuera de la crecida, el día 20 debería ser igual al 2,5 (variación 0, y la lámina de crecida se retira): **es una deducción**. El día 5 cae en la crecida, de la que solo hay 6 y 18 horas.
- La retirada de la crecida **con** muro, y el muro en diagonal o sobre un meandro.
- La absorción con el suelo montado y la causa del desborde de la cabecera.
- La partida con GPU (todo es la gemela en CPU), y en qué día y con qué altura de muro lo vio el usuario.
