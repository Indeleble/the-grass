# Decisiones del usuario — auditoría de spikes y propagaciones (2026-12-20)

Origen: `production/informes/revisiones/auditoria-spikes-2026-12-19.md` (§3, preguntas 1 a 8) y la ronda de confirmaciones del mismo día. Decididas una a una por el usuario.

| # | Tema | Decisión | Dónde queda |
|---|---|---|---|
| 1 | Captura del SP-8 (mapa visto desde arriba) | Cuando haya color por sustrato | Pendiente de la historia de color por sustrato (render) |
| 2 | Tormentas (ADR-0001) | Por región, sin distribuir por el mapa | Pendiente de reflejar en clima/ADR-0001 con `/propagate-design-change` |
| 3 | Máquina de referencia (ADR-0002 P9) | Esta máquina (31,7 GB de RAM); una más modesta se define más adelante | Pendiente de reflejar en ADR-0002 P9 |
| 4 | Guías Y/Z del trazado | Teclas Y y Z **y además botones en la interfaz** | Criterio nuevo en las historias 049, 053 y 054 de herramientas-de-trazado |
| 5 | Pendientes de acequia | Mínima y máxima en `data/`, con 0,003 de partida; el valor definitivo con obras hidráulicas en pantalla | Épica `obras-hidraulicas` |
| 6 | Tope total por paso de simulación (SP-9) | No se fija con el valle de 2.000 m, que es provisional (D125); **el mapa mínimo del diseño es de 4 km (4 a 8 km)**. Se mide a 4 y 8 km con el hito D129 y se propone el número con datos | Pendiente de medida |
| 7 | Presupuestos de guardado (SP-9) | Con el primer guardado real del valle, medidos a 4 y 8 km | Historia de guardado y carga |
| 8 | Caudal de primavera que desborda el cauce de 3 m (SP-1, hallazgo 7) | Desborda: es orografía y el agua manda; no se ensancha el cauce | Hidrología: comportamiento esperado |

## Confirmadas en la misma ronda
- Rejilla 013: opción B (quien posee los montones rehace el cierre al cargar; los ADR no cambian).
- Épicas aplazadas `obras-hidraulicas`, `render-de-instancias`, `luz-y-entorno` y `rutas-y-transporte-de-colonos`: capa Núcleo, disparadores y recursos 017/018 en su épica, como se crearon.
- Propagaciones aplicadas por la principal en modo admin: marca `[[clave]]` en lugar de `⟦clave⟧` (ADR-0027 y documentos que la citan; la pregunta del literal no ASCII de ADR-0026 y ADR-0027 queda cerrada), pregunta 9c de ADR-0014 cerrada por R25, I6 e I10 de `herramientas-de-trazado/pruebas.md`.
