# Historia 042: Un camino que sale de una pasarela baja en rampa hasta el suelo

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Bloqueada (contar archivos contra el código y partir si pasan de 5)
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: L
> **Origen**: el usuario, jugando (2026-12-30): desde un extremo de pasarela no le deja trazar un camino («Demasiado lejos del suelo»). El plan de la pasarela (`production/informes/revisiones/pasarela-plan-2026-12-28.md`) avisaba de que la altura de 0,5 m pedía una historia de rampas, que no se escribió.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada; regla 1 y regla 9, «Extremos» y «Pasarela suelta»)

## Lo que pide el usuario
Trazar un camino entre un extremo de pasarela y el suelo, con la rampa generada sola **hasta que toque el suelo**. El objetivo general: una herramienta completa de caminos e infraestructuras cuyo paso de colonos sea lo más real posible.

## Criterios de aceptación
- [ ] Test antes: desde el nodo de un extremo de pasarela se puede trazar un camino hacia el suelo; el tramo toma la altura del tablero en la unión.
- [ ] La rampa baja con la pendiente máxima del tipo (o el límite del jugador) hasta tocar el suelo, y desde ahí sigue como se trace `[PREGUNTA: aplicada la recomendada]`. La regla 4 y la 9 describen una rampa uniforme entre los dos clics: si esto la cambia, se propone el texto antes de programar.
- [ ] Si no llega al suelo antes del final del trazo, se rechaza con un motivo que diga que hace falta más largo.
- [ ] El camino construido une las dos redes: se puede andar del suelo al tablero.
- [ ] La rampa se ve en el valle, con su terreno.
- [ ] Los avisos «Prolongar camino» y «No se puede construir» no se pisan en pantalla (captura del usuario, `caminopasarelamal_1.png`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
