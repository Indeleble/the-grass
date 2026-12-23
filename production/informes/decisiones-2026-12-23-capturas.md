# Capturas revisadas por el usuario (2026-12-23)

Partida desde `main` (`45346e29`). Capturas del usuario en `C:\Users\Usuario\Pictures\Screenshots` (`riomal.png`, `riodesborde.png`, `anillos.png`).

| Historia | Veredicto del usuario | Notas |
|---|---|---|
| render 026 (agua) | Lámina OK, **no aceptada** por el borde del mapa (CA-H026-4) | No se aprecia movimiento: solo lámina continua |
| herramientas 081a, 081b, 045, 046b, 082 | Caminos «todo bien» | Salvo el anillo (abajo). La medida CA-H046b-3 sigue pendiente. El cierre en lote pide listarlas y un sí explícito |

## Hallazgos abiertos de esta revisión

1. **Agua fuera del mapa (medio).** En los bordes aguas arriba o aguas abajo la lámina sobresale del terreno y se levanta (`riomal.png`, `riodesborde.png`). Causa sin confirmar: el sombreador descarta fuera de `map_cells × cell_side_m`; habría que comprobar dónde acaba el terreno dibujado.
2. **Crecida (por medir).** Entre el día 3 y el 6 de primavera el agua llena el cauce antiguo y sube por la rambla (`riodesborde.png`). Puede ser el pico de primavera (hidrología, regla 3: 3 días, +4× el caudal de primavera). No verificado: falta medir entrada, salida y volumen almacenado por día.
3. **Anillo no construible (medio).** Un trazo cerrado sobre sí mismo da `min_ring` aunque tenga muchas curvas (`anillos.png`): `RoadPlanTopology.Ring` cuenta solo nodos de unión. Debe resolverlo la 079 (nodos de curva, tras la 079b); añadir este caso a sus criterios. No verificado con la 079.
4. **Aviso que se queda (menor, por confirmar).** En una captura sin nombre de las 08:09 el texto «No se puede construir… tres nodos» aparece sobre un plano dibujado en blanco.
