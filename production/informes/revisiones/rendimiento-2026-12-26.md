# Lentitud de SimCli — medición del 2026-12-26

**Equipo:** i7-13700HX (16 núcleos, 24 hilos), enchufado, plan Equilibrado, sin otros procesos con carga. Release, semilla 1, un día de juego (1.080 pasos) salvo donde se diga.

| Caso | Tiempo real | Tiempo de procesador | Memoria pico |
|---|---|---|---|
| `main` (e7b1a2c4), 24 hilos | 194 s | 3.569 s | 1,7 GB |
| `main`, `--no-river` | 6 s | 27 s | 1,6 GB |
| Antes de montar la hierba (`f19db9ef^1`) | 214 s | 3.802 s | 1,7 GB |
| Versión del 2026-12-16 (`41d9ed06`) | 181 s | 3.257 s | 1,4 GB |
| `main`, `DOTNET_PROCESSOR_COUNT=8` | 202 s | 1.527 s | 1,8 GB |
| `main`, dos a la vez con 8 hilos cada una | 342 s y 308 s | 2.608 s y 2.337 s | 1,8 GB |

Los hashes del día 1 son iguales con 8 y con 24 hilos (`1ba03d3a9faf04ae`).

## Conclusiones
1. **El coste es el agua** calculada en el procesador: sin río el día baja de 194 s a 6 s (unos 180 ms por paso).
2. **La hierba no es la causa** y el código de hoy no es claramente más lento que el del 2026-12-16 (una sola medida por caso).
3. **No explicado:** el 2026-12-16 se anotaron 30 días en unos 40 min (80 s por día) y hoy esa misma versión tarda 181 s el primer día. Puede ser el equipo o que los días siguientes fueran más baratos; no se ha comprobado.
4. **Dos ejecuciones a la vez con 24 hilos se estorban:** en el soak parado, unos 9,5 min por día cada una. Con 8 hilos cada una, unos 5,7 min.
5. **El juego no usa este cálculo:** el agua de la partida con ventana va en la tarjeta gráfica (hidrología 029). No se ha medido dentro del juego.

## Propuesta
- Desde ya, sin tocar código: lanzar las dos ejecuciones del soak con `DOTNET_PROCESSOR_COUNT=8`. Estimación: 10 días, unos 60 min; 30 días, unas 3 h.
- Después, si molesta: un spike sobre el coste del gemelo de CPU del agua.
