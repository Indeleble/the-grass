---
titulo: Zanjas de 0,5 y 1 m — técnicas para dibujarlas y simularlas
sistema: transversal
estado: borrador
fecha: 2026-12-29
relacionados: [docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-acequias-libres.md, docs/30-investigacion/spike-agua-subrejilla-embalses.md, docs/30-investigacion/spike-agua-refinado-local.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, production/epics/obras-hidraulicas.md, prototypes/spike-suavizado-terrain3d/INFORME.md]
origen: encargo de la sesión principal por la pregunta del usuario sobre zanjas de menos de 2 m
---

# Zanjas de 0,5 y 1 m: cómo dibujarlas y simularlas

Etiquetas: **[medido]** en un spike del proyecto; **[código]** leído hoy; **[cálculo]** cuenta hecha aquí; **[análisis]** razonamiento propio sin medir. No se ha ejecutado nada para este informe.

## 1. Respuesta corta

- **Sí se puede, y la técnica del agua ya está aprobada:** el **canal de cara** de ADR-0020. La celda sigue siendo de 2 m, pero entre dos celdas puede haber un conducto de 0,5 o 1 m con su fondo, su largo y su volumen reales. Frente a una rejilla fina: caudal ≤ 1,3 % de error, agua almacenada entre −3,7 y +0,8 % **[medido]**.
- **No es una alternativa a las acequias: es su núcleo.** «Zanja estrecha» y «acequia» son la misma física. No hay atajo barato que evite ese trabajo sin mentir en el agua.
- **Lo nuevo está en el dibujo:** la talla por píxel de las zanjas de 2 m puede servir también para 0,5 y 1 m, con cambios, en vez de una malla aparte. Sin probar.
- **Límite que queda:** dos zanjas dentro de la misma celda de 2 m comparten agua. La salida barata es que la herramienta no deje trazarlas ahí.

## 2. Hechos

### Rejilla y agua
| Hecho | Fuente |
|---|---|
| Suelo y agua comparten celda de 2 m, constante técnica. Mapa de 4 km: 4 M de celdas, 8 M de caras | `src/Simulation/Geometry/GridResolve.cs`, `data/world/map_generation/map_generation.jsonc` |
| Agua local-inercial con cantidades enteras de 0,1 L; una sola altura de agua por celda; el paso entre celdas mide siempre 2 m de ancho | `src/Simulation/Water/FaceMoves.cs`, `SurfaceFlux.cs`, `WaterState.cs` |
| Estado: 20 B por celda, 80 MB por copia | `WaterState.cs` **[cálculo]** |
| El terreno ya guarda canales de cara (`FaceChannelRow`: ancho, fondo, largo, apertura), con hash y guardado, y el trazo ya se reparte en caras (`ResolveChannel`). El agua los recibe, **pero aún no los usa** («only kept, until story 009») | `FaceChannels.cs`, `ChannelResolve.cs`, `CpuWaterSolver.cs` |
| ADR-0001 D1 (aprobado): una sola rejilla, sin refinado ni red 1D | ADR-0001 |

### Cómo se excava hoy
- Entra en la zanja toda celda cuyo **centro** cae en la banda, y baja entera a un fondo único y horizontal (`StrokeBand.cs`, `TerraformingPlanEvaluator.cs`). Con 0,5 o 1 m muchas celdas se perderían y la zanja quedaría a trozos.
- Mínimo y paso de ancho: 2 m (`data/game/tools/drawing.jsonc`). El 2026-12-23 el usuario confirmó ese mínimo y que 0,5 y 1 m los daría la acequia, justo después de la zanja (`production/informes/decisiones-2026-12-23-zanja.md`, decisión 6).

### Suelo y verde de la orilla
- Infiltración y evaporación actúan sobre los 4 m² de la celda (`Infiltration.cs`, `OpenWaterEvaporation.cs`).
- La humedad real solo la calcula el solver de CPU; el de GPU no la declara (`RunsSoilMoisture`). La vegetación tiene una humedad provisional por distancia al agua **visible**: máxima hasta 4 m, nada a 12 m (`data/ecology/vegetation/vegetation.jsonc`). «Visible» son 5 cm de agua (`data/water/hydrology/hydrology.jsonc`).

### Dibujo
- La zanja se talla por píxel con un campo de distancia (muestra de 0,5 m) y la cota del fondo (`DugShape.cs`, `DugFieldTile.cs`, `dug_field.gdshaderinc`); la lámina se recorta con la misma forma.
- Cuatro cosas impiden usarlo tal cual por debajo de 2 m: la forma sale de celdas enteras; la muestra es tan ancha como la zanja; el pie del talud entra 0,3 m por lado, más que medio ancho de 0,5 m; y la lámina supone al menos 2 m.
- Con canal de cara el terreno **no baja**, así que no hay que reconstruir el suelo sin excavar. Eso simplifica el dibujo.
- ADR-0017 D5 y su nota del 2026-12-28 dejan la acequia como malla aparte. Usar el campo exige una **nota posterior a ADR-0017**, que aprueba el usuario.

## 3. Por qué interesa con agua escasa **[cálculo]**

Caudal de verano, 0,006 m³/s; pendiente 0,001; Manning 0,035; sin rozamiento de paredes:

| Ancho | Calado | Velocidad | ¿Llega a los 5 cm de «visible»? |
|---|---|---|---|
| 2 m | 3,3 cm | 0,09 m/s | no |
| 1 m | 4,9 cm | 0,12 m/s | casi |
| 0,5 m | 7,5 cm | 0,16 m/s | sí |

La zanja estrecha no es solo estética: con poca agua, la de 2 m la extiende hasta que casi no se ve.

## 4. Opciones

- **A. Solo visual:** simular 2 m y dibujar 1 m.
- **B. Canal de cara** (ADR-0020): conducto de ancho real entre celdas; el terreno no baja.
- **C. Anchura efectiva o porosidad:** la celda baja y se corrigen su capacidad y el ancho de paso.
- **D. Batimetría sub-celda (Casulli):** tabla volumen-nivel por celda y conductancia por cara.
- **E. Red 1D o clones de celda:** cada zanja con su propia agua, acoplada a la rejilla.
- **F. Refinamiento local** a 1 o 0,5 m alrededor de la zanja.
- **G. Celdas de 1 o 0,5 m en todo el mapa.**

B es la forma dispersa de C y D: solo gasta donde hay zanja. Se parece al canal de subrejilla de LISFLOOD-FP (Neal y otros, 2012).

### Comportamiento
| | Diagonal | Dos zanjas en una celda | Cruces | Rellenos, muros y presas |
|---|---|---|---|---|
| A | bien si la banda es de 2 m; el agua va en escalera bajo el dibujo | se funden en un foso | como hoy | como hoy |
| B | bien: 0–45° y arcos **[medido]** | **comparten agua**; hay que impedirlo | una celda une las ramas; con 3 o más caras, sin medir | hay que quitar el canal antes de rellenar o levantar muro; demoler no tiene historia |
| C | exige elegir caras, como B | comparten agua | como B | como hoy, pero con el terreno hundido 2 m |
| D | bien con tablas finas | comparten agua | bien | un muro interior deja pasar el 64–72 % **[medido]** |
| E | bien | **separadas** | nodo explícito | reglas nuevas en cada nodo |
| F | escalera más fina | separadas si hay celdas entre ellas | bien | bien, con muros a dos escalas |
| G, 1 m | con zanja de 1 m, el mismo problema que hoy con 2 m | separadas a 2 m o más | bien | bien, recalibrando |

### Agua, suelo y lo que miente al jugador
| | Caudal y volumen | Humedad y verde | Qué miente |
|---|---|---|---|
| A | tallar 2 m para una acequia guarda 1,4 (1 m) a 1,8 (0,5 m) veces más agua y llega 40–80 % tarde **[medido]** | sobre 4 m² | se ve estrecha y traga como ancha; con agua escasa parece rota |
| B | error de la sección 6 | sobre 4 m²: hay que corregirlo | nada grave con la regla «una zanja por celda» |
| C | como B **[análisis]** | igual que B | la celda está 1 m más baja aunque se vea llana |
| D | volumen exacto; paso según la tabla | igual que B | fugas por muros interiores |
| E | como B o mejor **[análisis]** | acople propio con el suelo | poco |
| F | muy fiel **[medido, de 8 a 2 m]** | correcto en la celda fina | poco |
| G | fiel si hay varias celdas por ancho | correcto | poco |

### Coste, determinismo y esfuerzo
| | CPU, GPU y memoria (mapa de 4 km) | Determinismo, guardado y mods | Esfuerzo (historias, estimación) |
|---|---|---|---|
| A | ninguno apreciable | sin cambios | 2–3 |
| B | GPU: +0,5 a +2,7 % con 200 acequias (40 km), +2,9 % con 2.000; 0,7–6,7 MB **[medido]** | resuelto en ADR-0020: mismo hash con 1 y 16 hilos; tabla ya guardada; anchos en `data/`, mods por comando | 18–20 |
| C | parecido a B | dos campos nuevos por celda | más que B, sin ventaja |
| D | tablas por celda con zanja y nivel no lineal | tablas en hash y guardado | más que B |
| E | bajo en cálculo, alto en complejidad | segundo almacén de agua en hash, guardado, CPU y GPU; cambia ADR-0001 D1 | B + 6–8 |
| F | +68 % en el pico (8 a 2 m) **[medido]**; dos ritmos de paso | dos rejillas en hash y guardado; cambia ADR-0001 D1 | 12–16 o más |
| G | tabla siguiente | cambia ADR-0001 y ADR-0008; recalibra agua, caminos y terreno | no estimado |

### Coste de celdas más pequeñas en todo el mapa **[cálculo]**
Dividir la celda por 2 da 4 veces más celdas y el doble de subpasos: ×8. Por 4: ×64.

| Celda | Celdas | Pico GPU (presupuesto 4 ms) | Un día de juego en la CPU | Estado del agua por copia |
|---|---|---|---|---|
| 2 m (hoy) | 4 M | 3,7 ms **[medido, antes de cambios que añadieron coste]** | 194 s **[medido]** | 80 MB |
| 1 m | 16 M | ~30 ms | ~26 min | 320 MB |
| 0,5 m | 64 M | ~236 ms | ~3,4 h | 1,28 GB |

Además, con 0,5 m la unidad de 0,1 L equivale a 0,4 mm de agua, más que la lámina mínima que fluye (0,1 mm): habría que cambiar también la unidad. **Descartable por coste.**

## 5. Huecos encontrados, útiles se elija lo que se elija

1. **El suelo cobra de más. [cálculo]** Una zanja de 0,5 m moja 1 m² por celda en recto, pero infiltra y evapora como 4 m²: ×4 (×5,7 en diagonal). Con 1 m, ×2 (×2,8). Contando las paredes mojadas el exceso es menor. En 500 m de zanja la percolación continua es solo del 1–4 % del caudal diario de verano, pero empapar el suelo limoso la primera vez pide unos 180 m³, un 35 % de un día de verano. Ninguna ficha de acequias lo recoge.
2. **«Agua visible» se diluye. [cálculo]** Si se mide sobre 4 m², una zanja de 0,5 m necesita 20 cm de agua para contar como visible, y una de 1 m, 10 cm. Sin corregirlo, no daría verde con poca agua. Hay que medir la profundidad **dentro de la zanja**. La historia 009 lo deja como pregunta abierta.
3. **Fondo horizontal.** La zanja actual no tiene pendiente (decisión del 2026-12-23); la acequia la lleva por defecto (0,003) y admite 0. Los errores medidos son con pendiente 0,001 y 0,03–0,06 m³/s; **falta medir fondo horizontal y 0,006 m³/s**.
4. **Uniones de tres o más caras, sin medir** (ADR-0020).
5. **Quitar una zanja estrecha** (rellenar, muro o presa encima) no tiene historia. En un MVP que permite excavar y rellenar, el jugador lo echará en falta.
6. **Dependencia:** la historia 006 está bloqueada por la sesión `r323` y frena la 009 y la 013.

## 6. Recomendación (decide el usuario)

**Opción B: la herramienta de zanja ofrece 0,5 y 1 m, y por debajo usa el canal de cara de las acequias.** El jugador ve una sola herramienta con más anchos. Incluye:
1. el núcleo de acequias escrito (datos, entidad, agua en CPU y GPU, publicación);
2. dibujo con el campo de lo excavado, con muestra de 0,25 m o menos y talud proporcional al ancho;
3. suelo y «agua visible» medidos con la superficie y la profundidad reales de la zanja;
4. regla: **dos zanjas estrechas no pueden pasar por la misma celda si no se unen**; la herramienta lo rechaza al trazar. En la práctica, unos 2–3 m de separación.

**Por qué no las otras.** A miente justo en lo que importa, el agua escasa. C y D no resuelven nada que B no resuelva. E solo gana en zanjas muy juntas; puede añadirse después si se echa en falta. F y G contradicen decisiones aprobadas y cuestan mucho más.

### Precisión esperable frente a una rejilla fina
| Magnitud | Error medido (ADR-0020, S-7c) | Sin medir |
|---|---|---|
| Caudal | ≤ 1,3 % | 0,006 m³/s, fondo horizontal, uniones |
| Volumen almacenado | −3,7 a +0,8 % | lo mismo |
| Llegada del agua | 0–10 %; 1 m de ancho en seco, +20 % (12 frente a 10 min) | lo mismo |
| Pérdidas al suelo | — | hoy hasta ×4–×5,7 de superficie; hay que corregir |

### Esfuerzo frente a las acequias (estimación)
| | Historias |
|---|---|
| Acequias tal como están escritas: 18 pendientes, con la 017 partida en 3, más el prototipo de aspecto | ~20 + prototipo |
| Recomendada: las mismas, sin prototipo, malla ni quizá la 015a; con campo fino (2–3), suelo y visibilidad (1–2) y regla de celda (1) | ~18–20 + spike |
| Quitar o rellenar una zanja estrecha: falta en ambas | +1–2 |

**Cuestan casi lo mismo.** La pregunta real no es «¿truco o acequias?», sino «¿entran las acequias en el MVP, y se presentan como herramienta aparte o como anchos de la zanja?».

**Recambio barato:** A solo para 1 m, 2–3 historias, sabiendo que guarda alrededor de 1,4 veces más agua y llega tarde. No la recomiendo para 0,5 m.

## 7. Spike mínimo

Prototipo desechable en `prototypes/spike-zanjas-estrechas/`, a partir de `prototypes/spike-acequias-libres/sim/` y de una copia de la escena de prueba `DugTrial`. Referencia: la misma zanja en rejilla de 0,125 m (ancho 0,5) y 0,25 m (ancho 1).

**Parte 1, agua (CPU).** Anchos 0,5 y 1 m; a 0°, a 45° y en arco; fondo horizontal y pendiente 0,001; 0,006 y 0,03 m³/s; toma desde una zanja de 2 m; unión en T y cruce; dos paralelas a la separación mínima que admite la regla; con y sin pérdidas al suelo.

**Parte 2, dibujo (Godot).** Los mismos trazos con muestra de 0,25 m (y 0,125 m si no basta), con agua, junto a una zanja de 2 m.

| Criterio, fijado antes de medir | Pasa si |
|---|---|
| Caudal en régimen | error ≤ 5 % |
| Volumen almacenado | error ≤ 10 % |
| Llegada del agua | error ≤ 10 %; ≤ 20 % con 1 m en seco |
| Agua entre zanjas no unidas | 0 |
| Infiltración más evaporación, ya corregidas | error ≤ 15 % |
| Balance de agua y celdas negativas | 0 y 0 |
| Determinismo | mismo hash con 1 y 16 hilos |
| Borde dibujado frente al trazo | desvío ≤ 0,10 m, sin cortes ni dientes |
| Coste del dibujo | terreno ≤ 2 ms de GPU (hoy 1,95: **muy justo**) y tesela ≤ 2 ms de mediana (hoy 1,29) |
| Lectura a 40 m de cámara | el usuario distingue 0,5, 1 y 2 m en captura |

**Qué se hace si falla.** Fondo horizontal: la zanja estrecha lleva pendiente, como la acequia escrita. Uniones: el MVP sale sin cruces de zanjas estrechas. Dibujo: malla aparte, según `prototypes/aspecto-acequia/README.md`. Caudal o volumen en recto: se para y se vuelve a ADR-0020. El spike termina con su `## Destino`.

## 8. Preguntas para el usuario

1. `[PREGUNTA]` ¿Entran en el MVP las zanjas de 0,5 y 1 m con el núcleo de las acequias? Sí, tras el spike **(recomendada)** / solo 1 m visual por ahora / se queda en 2 m.
2. `[PREGUNTA]` ¿Una herramienta o dos? Anchos de la zanja **(recomendada)** / herramienta de acequia aparte, como dice la especificación. La primera obliga a cambiar la especificación aprobada.
3. `[PREGUNTA]` ¿Fondo de la zanja estrecha? Horizontal como la de 2 m, si el spike lo valida **(recomendada)** / con pendiente, como la acequia.
4. `[PREGUNTA]` ¿Se acepta que dos zanjas estrechas no puedan ir a menos de unos 2–3 m sin unirse? Sí **(recomendada)** / no, y se paga la opción E.
5. `[PREGUNTA]` ¿Nota a ADR-0017 para dibujarlas con el campo de lo excavado? Decidir con las capturas del spike **(recomendada)** / mantener la malla aparte.

## 9. Fuentes externas

- Clones de celda y arista contra los flujos falsos entre zonas separadas (Begmohammadi y otros, 2021; leído el resumen, sin cifras de error ni de coste): https://ccht.ccee.ncsu.edu/awr-2021-clones/
- Vistas solo en resultados de búsqueda, **sin abrir**; orientan, no prueban nada:
  - Canal de subrejilla, Neal, Schumann y Bates, 2012 (la página rechazó la lectura): https://research-information.bris.ac.uk/en/publications/a-subgrid-channel-model-for-simulating-river-hydraulics-and-flood/
  - Subrejilla de Casulli y clonado: https://arxiv.org/html/2601.01895v1
  - Subrejilla en modelos de inundación, 2025: https://gmd.copernicus.org/articles/18/843/2025/
  - Porosidad: https://orbi.uliege.be/bitstream/2268/214640/1/Revision%202%2C%20Manuscript.pdf y https://escholarship.org/uc/item/7b8336tr
- Las cifras de precisión y coste de B, D y F salen de los spikes del proyecto citados en la cabecera, no de estas fuentes.

## 10. Segunda opinión (adversaria, 2026-12-29)

De `technical-director`, en solo lectura: nada ejecutado ni medido, sin fuentes externas nuevas. Lo que no lleva archivo es **[análisis]** propio y pide el spike de 10.3.

### 10.1 Qué se sostiene y qué no
| Afirmación | Veredicto | Fuente |
|---|---|---|
| Errores de B (≤ 1,3 %, −3,7 a +0,8 %, +20 % en seco) | **Cierta**, pero con acequia **en pendiente** y 0,03–0,06 m³/s. Para la zanja horizontal del MVP no hay ninguna medida | `spike-acequias-libres.md:102-118`, ADR-0020 «Spike» |
| «A guarda 1,4–1,8 veces más y llega 40–80 % tarde» | Cierta en ese mismo caso. El mismo spike da a la zanja tallada de 2 m **el mismo caudal en régimen** (≤ 1,3 %): solo difieren el llenado y el volumen | `spike-agua-cfl-local-acequias.md:300-301,314` |
| §3: «la de 2 m extiende el agua hasta que casi no se ve» | **No se sostiene para el MVP.** La tabla supone pendiente 0,001 y todo el caudal de verano por la zanja. La zanja del MVP es horizontal (decisión 1 del 2026-12-23): se llena por remanso hasta el nivel del río y su calado **no depende del ancho**. El ancho cambia el volumen y el tiempo de llenado | `decisiones-2026-12-23-zanja.md:5`; **[análisis]** |
| «B no contradice ADR-0001» | Cierta: D7 la manda. Pero D7 dice «sin bajar la celda»: A y C también chocan con su letra y el informe no lo dice | `adr-0001-metodo-del-agua.md:99` |
| GPU +0,5 a +2,9 % | Cierta, en el núcleo del spike. Con el núcleo real sigue pendiente (criterio 1 de ADR-0020) | ADR-0020, nota S-7d |
| «Terreno ≤ 2 ms, hoy 1,95» | Cierta. Con 0,05 ms de margen, una muestra de 0,25 m (4 veces más texels) casi seguro falla ese criterio tal como está escrito | `spike-suavizado-terrain3d/INFORME.md:40`, ADR-0017:376 |
| «18–20 historias» | La cuenta es correcta (19 y prototipo, 1 hecha). «Cuestan casi lo mismo» sale por construcción: la recomendada **es** la épica. Diez de sus historias (001, 003–006, 013–015, 015a, 016) son entidad, herramienta y cableado de la acequia, que la zanja ya tiene. No se estimó reutilizarlos | `production/epics/obras-hidraulicas.md` |
| «C: más que B, sin ventaja» | **Sin respaldo:** no hay estimación. Ver T2 | — |
| §5.1 «el suelo cobra ×4» y punto 3 de la recomendación | **No afecta a lo que ve el jugador hoy.** El juego monta el solver de GPU, que no calcula humedad; el verde sale de la distancia al agua visible. Además la infiltración se corta cuando el suelo se llena: es un coste de una vez, no continuo. Solo cuenta en SimCli | `HostedGame.cs:123`, `IWaterSolver.cs:62`, `Infiltration.cs:90,121`, `WaterProximityMoisture.cs` |
| Hueco 5 (quitar o tapar una zanja estrecha, +1–2 historias) | **Infravalorado.** La presa es parte del objetivo del MVP; con canal de cara, un muro sobre el canal es conducto o compuerta (ADR-0020 D5, D6; filas OH5 y OH7 sin historia) | épica, «Pendiente» |

### 10.2 Técnicas que faltan
| | Qué es | Diagonal | Fugas entre zanjas | Caudal escaso |
|---|---|---|---|---|
| **T1. Zanja estrecha dibujada** | La A del informe, bien acotada: se excava como hoy la cadena de celdas que cruza el eje y se dibuja con su ancho real. Cero cambios en el agua | Como la zanja de hoy | Dos zanjas en celdas vecinas se unen: hace falta una celda libre (unos 4 m entre ejes) | Calado correcto por remanso. Traga 2 veces (1 m) o 4 veces (0,5 m) más agua: 500 m × 0,3 m son 300 m³ frente a 75, unas 14 h del río en verano frente a 3,5 **[cálculo]** |
| **T2. Celda estrecha** | T1 más un factor por celda de zanja: nivel = fondo + agua × k y paso de ancho 2 m / k. Con k = 2 y 4 (1 y 0,5 m) son enteros exactos. Toca `FaceMoves.Side`, `SurfaceFlux`, el resumen y `water_step.glsl`; sin caudal de canal, sin formato TFx, sin SCp | En escalera, el largo sobra hasta un 41 % a 45° (lo que S-7 midió sin corregir). Corregible con k = 4 m² / (ancho × `T/n`), ya no entero exacto: a medir | Como T1 | Volumen y velocidad reales. A 0,5 m la unidad de 0,1 L es 0,1 mm de calado: justa, a medir |
| T3. Solo ancho de paso por cara | Estrecha el paso sin tocar lo que guarda la celda | — | — | No arregla ni volumen ni calado. **Descartada** |
| T4. Cara cerrada entre zanjas no unidas | Umbral a cota de orilla en la cara, tabla dispersa | — | Permite zanjas en celdas contiguas con T1 y T2 | — |
| T5. B sin entidad de acequia | La herramienta de zanja escribe las filas de cara que ya existen (`FaceChannels`, `ResolveChannel`, puerto 002 hecho) | Bien **[medido]** | Solo dentro de la misma celda | Sin medir a 0,006 m³/s ni en horizontal. La presa queda sin resolver |

**Lo que T1 y T2 pagan:** la celda entera baja, así que para caminos y edificios la zanja sigue ocupando 2 m (el motivo de ADR-0001 D7), y con el campo inundado la celda estrecha guarda menos de lo real. A cambio, rellenar, muros y presa funcionan como hoy. T2 necesita una nota posterior a ADR-0001 D7 aprobada por el usuario.

### 10.3 Camino más corto (propuesta; decide el usuario)
**Spike mínimo** `prototypes/spike-zanjas-estrechas/` (carpeta nueva: pide permiso), en dos partes independientes.
- **Parte B, dibujo (desbloquea la fase 0):** la del §7, con 0,5 y 1 m junto a una de 2 m, con agua y con un muro dentro. Pasa si el borde se desvía ≤ 0,10 m, no hay cortes ni dientes y el usuario distingue los tres anchos a 40 m. El coste de GPU se da como dato frente a los 2 ms.
- **Parte A, agua (decide la fase 1):** copia desechable de la gemela. Zanja horizontal sin salida de 500 m desde el río, a 0,006 m³/s, anchos 0,5 y 1 m, a 0°, 22° y 45°; variantes T1, T2 con k entero y T2 con k corregido; referencia en rejilla de 0,125 y 0,25 m. Además: dos zanjas con una celda libre, muro dentro de la zanja y campo inundado por encima.

| Criterio | Pasa si |
|---|---|
| Calado final (todas las variantes) | error ≤ 1 cm |
| Volumen y tiempo de llenado (T2) | ≤ 10 % a 0°; ≤ 15 % a cualquier ángulo con k corregido |
| Agua quieta con k corregido | ningún caudal residual por encima de la lámina mínima |
| Agua entre zanjas con una celda libre | 0 |
| Balance, celdas negativas, hash con 1 y 16 hilos | 0, 0, igual |
| Subpasos con río | sin aumento |
| Dato para decidir | caudal que pierde el río mientras se llena, con T1 y con T2 |

**Fase 0 — verla en el juego (T1).** Tras la parte B y el cambio de `ancho_trazo_min_m` por `/propagate-design-change`.
1. Datos: anchos 0,5 y 1 m en `drawing.jsonc`, esquema, lector y validador (4 archivos).
2. Celdas de un trazo más estrecho que la celda: la cadena que cruza el eje (`StrokeBand`, `TerraformingPlanEvaluator`, `GridResolve`; 3).
3. Forma excavada con ancho real, muestra fina y pie proporcional (`DugShape`, `DugFieldTile`, datos de `terrain_view`; ≤ 5).
4. Sombreador y lámina por debajo de 2 m (`dug_field.gdshaderinc` y la lámina; ≤ 4; revisa `godot-shaders-specialist`).

**Fase 1 — que trague lo que parece (T2).** Solo si la parte A pasa y el usuario aprueba la nota a ADR-0001 D7.
5. Capa dispersa «ancho de zanja» por celda en la rejilla, con hash y guardado (≤ 5).
6. Gemela: nivel y ancho de paso con el factor (≤ 4).
7. Resumen, planificador y «agua visible» con el calado real; publicación a la vista (≤ 5).
8. GPU: `water_step.glsl`, `water_summary.glsl` y búferes, con tolerancia frente a la gemela (≤ 5).
9. Cableado, SimCli y soak corto.

**Fase 2 — después del MVP.** La épica de acequias como está escrita (pendiente, compuertas, conductos). Entonces se decide si B sustituye a T2.

Total estimado: 4 historias para verla y 5 más para el agua, frente a 18–20 más la presa. **Son estimaciones mías: los archivos no están contados contra el código** (práctica 1 de épica) y la fase 1 depende entera del spike.

### 10.4 Preguntas
1. `[PREGUNTA]` ¿Camino? Fase 0 ya y fase 1 según el spike **(recomendada)** / directamente B, como propone el §6 / se queda en 2 m.
2. `[PREGUNTA]` ¿Se acepta en el MVP que la zanja estrecha ocupe la celda entera de 2 m para caminos y edificios? Sí **(recomendada)** / no, y solo vale B.
3. `[PREGUNTA]` ¿Dos zanjas estrechas en celdas vecinas se unen, como hoy las de 2 m **(recomendada)**, o la herramienta avisa? T4 queda para después.
4. `[PREGUNTA]` ¿Permiso para la carpeta `prototypes/spike-zanjas-estrechas/`?
