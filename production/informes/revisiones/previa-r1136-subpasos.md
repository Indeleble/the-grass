# Revisión previa: sesion/r1136-subpasos (obras-hidraulicas 010, subpasos con acequias)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1140-rev-subpasos (solo lectura, Opus) · **Diff**: `main...sesion/r1136-subpasos` (`72e0b7996` test → `05b308e3d` feat → `f1871cb36` docs → `a81bd2a04` refactor)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos (2026-12-29, sesión r1142-repaso-subpasos)
Mirados los 4 commits nuevos: `b05011ade` (test) → `e636c9cef` (feat) → `1633f04e6` (test) → `827d3b3d6` (docs). Los tres hallazgos quedan cerrados y no hay ninguno nuevo.

- **Hallazgo 1, cerrado**: la ficha recoge las caras muy cortas como `[PREGUNTA]`, con la tabla, la recomendación y su límite (antes de la 012a y la 016). Espera al usuario. Con el factor 0,8, los valores en que manda la acequia suben un 25 %; la ficha lo dice.
- **Hallazgo 2, cerrado**: el usuario aprobó `cfl_channel_factor` = 0,8. Está en `data/water/core/`, es obligatorio, va de 0,1 a 1, entra en el hash del contenido y solo afecta a N₂. El criterio 3 se cumple: acequia cerrada, 120 pasos, Courant ≤ 1 en cada subpaso, nada de agua fuera al acabar cada paso y balance 0.
- **Hallazgo 3, cerrado**: hay un test para cada uno de los cuatro casos. Leídos contra el código, cada uno cubre el suyo. La ficha dice que fallan al romper el código; aquí no se ha repetido.
- **Pruebas**: 160 en Release, sin fallos (`ChannelS*`, `WaterSubstepPlanner`, `WaterCoreData`, `SessionWater*`). `comprobar-premisas`, `comprobar-historia`, `validar-docs` y `git diff --check`, sin hallazgos; se fusiona con `main` sin conflictos. Rápidas completas, lentas y SimCli con río (mismo hash) se citan de la ficha. Soak y arnés de GPU, sin pasar.

**Queda para la principal** (no se puede hacer en la rama):
- Nota del factor en ADR-0020 D4.
- Añadir a la 034 el caso de la acequia cerrada. El aporte grande de golpe (Courant 3,9 en la cabecera) también tiene ahí su destino.
- Preguntar al usuario por las caras muy cortas antes de la 012a y la 016.

---
Lo que sigue es la primera revisión (r1140), tal como se escribió: CON DEFECTOS, 3 hallazgos.

El código hace lo que pide ADR-0020 D4, y el guardado, el hash y la partida sin acequias están bien. **El criterio 3 a medias no impide integrar.** Antes hay que cerrar los tres hallazgos, que en la rama solo piden cambios en la ficha y en los tests.

## Hallazgos
1. **[MEDIO] Una acequia muy corta multiplica los subpasos de todo el mapa.**
   - **Dónde**: `src/Simulation/Water/WaterSubstepPlanner.cs` (N₂) y `ChannelLengths.ShortestCm` en `WaterSimulation.cs`.
   - **Escenario**: `BuildDitchHandler` acepta caras desde 5 mm (`Build_WithAFaceOfFourMillimetres_IsRejectedAndOneOfFiveIsAccepted`). N₂ une la cara más corta del mapa con la zanja más honda, aunque sean de acequias distintas. ADR-0020 D4 cuenta con caras de 1,41 m o más y un sobrecoste de +41 % como mucho; un trazo corto que cruza una sola cara no lo cumple.
   - **Medido** con `Plan` y un río de 1 m, que sin acequias da 158 subpasos:

   | Cara más corta | Zanja con 0,3 m de agua | Zanja con 1,2 m de agua |
   |---|---|---|
   | 1 m | 158 | 243 |
   | 10 cm | 1.211 | 2.422 |
   | 1 cm | 12.110 | 24.220 |

   - **Alcance**: hoy no llega al jugador (no hay herramienta y el resumen de la GPU no trae el campo). Sí llega con una orden de construir en la gemela, y al juego con la 012a y la 016.
   - **Arreglo en la rama**: escribirlo en la ficha como segunda `[PREGUNTA]`, con esta tabla. El remedio lo decide el usuario: un largo mínimo en el planificador (recomendado; sin medir) cambia D4, y un largo mínimo de trazo contradice el caso límite 18 de la especificación.
2. **[MENOR] La pregunta del criterio 3 se queda corta y no tiene destino.**
   - **Dónde**: ficha 010, «Pregunta abierta».
   - **Falta decir** que se sale agua de la zanja: en la acequia cerrada de la tabla de abajo, 191 L acaban en el campo en 2 h. Y que pasa igual con un río de 5 cm o de 1 m, no solo sin río.
   - **Arreglo**: añadirlo y nombrar el destino: la 034, que ya exige «Courant ≤ 1 en todas las caras con el N de la 010». Le falta el caso de la acequia cerrada.
3. **[MENOR] Cuatro comportamientos sin test.** Cambiando el código a propósito, los 286 tests elegidos (`ChannelS*`, retardo, caudal de canal, procesos y guardado) siguen en verde si:
   - `WaterSimulation.BeginStep` guarda la tabla de largos antes de que el solver acepte el paso;
   - `ReadSummary` admite la marca -2 sin ninguna lámina de canal;
   - `WaterChunkSummarizer.Still` no mira las zanjas;
   - la lámina sobre el fondo se redondea hacia abajo.
   - **Arreglo**: un caso para cada uno. Si el de `Still` no se puede observar, decirlo en la ficha.

## Criterio 3: ¿se puede integrar?
Sí. Medido aquí: acequia cerrada de 60 caras de 1,41 m, 1 m de ancho, 1,2 m de hondo, 1 m de agua, pendiente 0,001, 120 pasos de 60 s.

| Subpasos | Courant máximo por tramos de 30 pasos | N | Agua fuera de la zanja |
|---|---|---|---|
| Sin N₂ (como `main`) | 1,87 · 1,66 · 1,66 · 1,66 | 95-107 | 6.285 L |
| La rama | 0,91 · 1,01 · 1,12 · 1,11 | 159-176 | 191 L |
| Con factor 0,8 | 0,73 · 0,78 · 0,80 · 0,80 | 199-217 | 0 L |

- La rama mejora mucho lo que hay y no empeora nada: balance 0 en los tres casos.
- El factor 0,8 funciona en este caso y cuesta un 25 % más de subpasos. **Recomiendo aprobarlo.** Cambia un ADR aprobado, así que decide el usuario; conviene preguntarle a la vez por el hallazgo 1, porque los dos tocan D4.
- La 010 sigue `Implementada`, sin cerrar, hasta esa decisión. Debe estar aplicada antes de la 016, que es cuando el jugador podrá trazar acequias.

## Lo que se pidió mirar
- **Determinismo**: bien. N sale del resumen de hace R pasos y de las ediciones del propio paso. El mínimo no depende del orden del diccionario, y no hay reloj ni azar.
- **Guardado**: bien. La tabla de largos no se guarda: se vacía al cargar y la primera entrada la trae entera. Probado con cortes tras cada uno de los pasos 1 a 20, la mitad con una acequia recién puesta sin procesar: mismo hash al cargar y en los 20 pasos siguientes.
- **Guardados anteriores**: se leen igual, porque sin agua en zanjas los bytes son los de `main`. Uno de `main` con agua en acequias carga con lámina 0 y usa N₁ hasta gastar los resúmenes guardados, como hacía `main`.
- **Hash**: el campo entra solo si alguna zanja tiene agua, que es lo correcto porque decide los subpasos siguientes.
- **Partida sin acequias**: igual. SimCli con río, semilla 1: día 1 12:00 `53c88b320adbd892`; 24:00 `0c6d60f624eafa2c`, como en la ficha.

## Filtro y pruebas
- `comprobar-premisas`, `comprobar-historia`, `validar-docs` y `git diff --check`: sin hallazgos. La rama se fusiona con `main` sin conflictos.
- Pasados aquí en Release, sin fallos: 813 rápidas y las lentas de `Water`; 669 rápidas de `Session`, `HydraulicWorks`, `Guardado`, `SimCli` y `ChannelSubstep`. La batería rápida completa se cita de la ficha. No se han pasado el soak, el arnés de GPU ni las lentas de `Session` y `SimCli`.
- **Deuda**: TD-452 (historia 036 de hidrología) y TD-485 (046b) ya tienen destino; el disparador de TD-434 no se cumple.
- **Archivos**: 6 de producción frente a los 4 previstos; está explicado en la ficha y es razonable.
