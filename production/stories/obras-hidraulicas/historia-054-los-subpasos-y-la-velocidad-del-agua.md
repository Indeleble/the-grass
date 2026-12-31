# Historia 054: Una acequia inclinada no se llena de más

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Bloqueada (decisión del usuario: ver «Opciones»)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: `sesion/r1238-031-032` (solo la medida; sin código)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (creada y medida)

## Contexto
Defecto encontrado en la [031](historia-031-agua-entre-zanja-excavada-y-acequia.md). Una cara no puede sacar más de un cuarto del agua de su celda en un subpaso (`ChannelFlux`). El planificador cuenta la onda y no la velocidad del agua: si `v · Δt / L` pasa de 1/4, el tope sujeta el caudal y la acequia se llena de más (21 % con 0,5 m de ancho y 31 % con 1 m, a pendiente 0,01 y paso de 60 s). Es la misma causa que la [050](historia-050-el-tope-frena-la-acequia-en-pendiente.md).
**ADR**: ADR-0020 (aprobado), D1 y D4. Las tres opciones con arreglo piden nota.

## Criterios de aceptación
- [ ] Test antes: `TheWideSlopingDitch_IsAsDeepAsAloneWithTheSubstepsOfTheGame` (031) sin `Skip`.
- [ ] Con los subpasos del juego, la altura de régimen a pendiente 0,01, 0,02 y 0,05 es la de 32 subpasos por cada 2 s, ± 5 %.
- [ ] Balance exacto y ninguna celda negativa, también en los casos de `ChannelNarrowTests`. Gemela y GPU, en paridad.
- [x] Coste medido antes de aplicar nada (abajo).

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

**Conclusión:** el peor caso cuesta 3,1 veces más, no cabe en los 4 ms ni a 1x, y a 5x se notaría. Lo paga todo el mapa, y basta una acequia pequeña con un escalón para doblar lo de hoy. **No se ha aplicado.**

## Opciones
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

## Archivos
Opción 1, por contar antes de empezar: `ChannelFlux.cs`, `FaceMoves.cs`, `GpuChannelRecords.cs`, `water_step.glsl` y `water_ditch.glsl` (los dos últimos, en `src/WaterGpu`, sin reclamar en esta sesión).

## Dependencias
- Depende de: la decisión del usuario. Se solapa con: 050.

## Evidencias
**Fallo inicial**: el test de la 031 está escrito y omitido: altura de 0,106 m frente a una referencia de 0,120.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
