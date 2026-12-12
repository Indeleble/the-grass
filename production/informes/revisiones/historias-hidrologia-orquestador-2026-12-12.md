---
titulo: Revisión de historias de hidrología 032-041, estado-de-la-partida 004-005 y montaje 023
sistema: produccion
estado: borrador
fecha: 2026-12-12
relacionados:
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
  - production/informes/decisiones-2026-12-12.md
---

# Revisión de historias antes de programarlas (sesión r53, 2026-12-12)

Revisión solo de lectura frente a la especificación de hidrología y su `pruebas.md`, ADR-0013, ADR-0024, el manifiesto (2026-12-12b) y el código de `main` (b8a09ff6). Sin compilar ni ejecutar. Las correcciones que no necesitaban decisión ya están en las historias (marcadas «r53»), en los commits af284a26 y ceff45a7.

## Veredicto
Todas se pueden programar tras los cambios, salvo **hidrología 034, que hay que partir** (7 archivos). Montaje 023 deja de estar bloqueada.

## Hallazgos y lo aplicado

| Historia | Hallazgo | Aplicado |
|---|---|---|
| 032 | **Faltaban dueños** en el solver: la pasada de infiltración de la tormenta y el vertido de la lluvia pendiente (ADR-0013 D4), el factor de percolación por tramo (D6), la llegada de las capas derivadas por trozos sucios (D9) y las sumas de percolación por trozo (D2, D10). 018, 020 y 023 hacen las piezas sueltas; nadie las metía en la gemela. | Tres criterios nuevos; dependencias 014 y 017; conflicto con 040/041; nota: si la tormenta no cabe, 032b. |
| 033 / 034 | **Orden circular**: el cierre (033) necesita la percolación del día, que según ADR-0013 llega con la foto (034), y la 034 va después de la 033. | El cierre lee las sumas del solver (032) y la 034 las pasa a la foto sin cambiar el hash. |
| 033 | CA-44 incompleto: faltaba el factor fijado con el hueco y la descarga del exceso ese mismo día. Faltaban en el hash la lluvia pendiente y las sumas en curso (D10). | Criterios completados; dependencia 015. |
| 034 | La capa dispersa y la foto tienen que entrar en el hash y en el guardado: con esos archivos son **7, más de 6**. Faltaba la dependencia de 024 (aportes al suelo). | Lista de archivos real, aviso y dependencia. Propuesta de partición abajo. |
| 035 | «recalcula W_max, k y W_campo» era trabajo de 017 y no se podía comprobar aquí. | Criterio reescrito: el núcleo recorta W al recibir el trozo sucio (D9). |
| 036 | CA-20c «puede quedar cortado» no se puede comprobar. «Versión del ADR: las vigentes». | Mapa del test elegido para que quede cortado; fechas de los ADR. |
| 037 | CA-28c «cumple o queda anotada» no daba un resultado de pasa o falla. | Pasa si cumple o no supera la excepción documentada (0,032 / 0,026), y se anota lo medido. Nota del `x-clock` del manifiesto b. |
| 038 | Faltaba la parte de la pasarela de CA-18d; versiones vagas. | Añadida; fechas de los ADR. |
| 039 | La regla del manifiesto «cada cambio del núcleo, en gemela y GPU» no estaba en los criterios: tormenta, corte de columna, aportes, factor y películas. | Casos de mismo hash ampliados; dependencias 035 y 024. |
| 040, 041 | 040 no decía que desbloquea 032; 041 no enlazaba la especificación. | Corregido. |
| 032-039 | Citaban el manifiesto 2026-12-12; el vigente es 2026-12-12b (CFL 0,7 y `x-clock`, sin efecto en sus criterios). | Subido. |
| est. 004 | Con el mundo montado tras `generacion` (CA-EST004-7), los pasos de campamento y fundadores **no pueden recibir la cola del mundo por constructor**, como dice ADR-0024 «Interfaces». | Recomendada aplicada: el contexto da el mundo montado; emitir antes es fallo. |
| est. 005 | `GameStatePublisher` solo publica estado y resumen, y `GameStatePublication` tiene un solo texto de error: no cabe «fase, código y detalle» (ADR-0024 D4), y los archivos no estaban en la lista. **El descarte de la partida anterior no tenía dueño**: el orquestador no tiene la partida en curso. | Dos archivos más (5 en total); recomendadas aplicadas: código y detalle en la publicación; descarte como acción inyectada. |
| mon. 023 | El bloqueo ya estaba resuelto por CA-EST004-7; la «pide permiso para `data/`» de la 002 era antigua (D22). | Pasa a Lista (espera a 022 y est. 004). |

## Decisiones para el usuario (en lenguaje llano)
Todas tienen ya aplicada la recomendada; basta con «vale» o con elegir la otra.

1. **Partir la historia 034 (foto de humedad).** Tal como está toca 7 archivos. Propuesta: la 034 hace la foto diaria, la percolación que viaja con ella y su publicación; una historia nueva (042) hace la «vista de riego» (la foto más el riego de después) y mete foto y vista en el guardado y en la comprobación de partidas iguales. ¿La parto así?
2. **Cómo encuentran el mundo los pasos de la creación (est. 004).** El mundo nace a mitad de la creación, así que el campamento y los fundadores no lo tienen desde el principio. Recomendada: se lo pide cada paso al «contexto» de la creación cuando le toca. La otra: se construyen esos pasos justo después de crear el mundo. Da igual para el jugador; cambia cómo se programa.
3. **Quién tira la partida anterior al crear una nueva (est. 005).** Recomendada: quien tiene la partida abierta (el juego o SimCli) le pasa al creador una orden de «tírala», que este ejecuta antes de empezar. El creador no sabe nada más de la partida vieja.
4. **Qué se publica cuando falla la creación (est. 005).** Hoy solo cabe un texto. Recomendada: añadir un código fijo del motivo y un detalle técnico (no es texto para el jugador; la pantalla pone el suyo).

## Para la principal
- Índices o agregados: ninguno, salvo crear la 042 en la épica de hidrología si el usuario acepta la decisión 1.
- 004 y 005 citan el manifiesto 2026-12-03c: pasar `/story-readiness` antes de empezarlas.
- Fuera de mi alcance (no tocadas): 018 y 020 repiten el criterio D19 que en la práctica cumple la 032 dentro del solver (ellas son clases sueltas): conviene dejarlo como «la función admite trozos sin calcular» y que la prueba bit a bit sea solo de 032. La 022 dice «Desbloquea: Ninguna» y debería decir 032. La 023 de hidrología no dice que desbloquea 033.
