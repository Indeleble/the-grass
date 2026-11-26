# Instrucciones para la sesión admin — 2026-11-26

Todo lo que queda por aplicar en documentos aprobados tras las decisiones del 2026-11-25 y 2026-11-26. Solo se puede hacer en modo admin.

> **Aplicado el 2026-11-26** en la sesión admin (commits `e0d8899` a `df7b3a2`). Decisiones nuevas del usuario en esa sesión: sin detección de cruces, F2 con `margen_propuesta_pasarela_m`, sin vados (propagado a todos los documentos salvo `interfaz/avisos`, que ya no los usa), «tramo cortado por el agua» con el criterio de avisos, y el sitio del árbol muerto como elemento del mundo (pilar 5).

## Pasos
1. En el PC, abre una terminal en `C:\GameDev\The Grass` y ejecuta `tools\claude-grass.cmd admin`.
2. Comprueba que no hay sesiones en paralelo escribiendo en estos documentos (`tools\reclamos.ps1 -Accion listar`). Las sesiones en paralelo del 2026-11-26 (avisos, recursos, clima, ciclo de luz, atributos) no tocan ninguno: no se tocan sus carpetas.
3. Pega el prompt de abajo.
4. Revisa los cambios que proponga antes de cada commit.

## Prompt para pegar
```
Estás en modo admin (sesión principal). Aplica en documentos aprobados los cambios que el usuario ya ha decidido, en este orden, con /propagate-design-change cuando haga falta y pidiendo confirmación antes de cada commit:

1. Herramientas de trazado y terraformación: production/informes/cambios-de-diseno/propuesta-admin-2026-11-25.md. Lee primero las notas del principio: hay correcciones obligatorias (altura_pilar_max_m en lugar de altura_pasarela_min/max_m; CA-45f con un pilar a cada lado del camino; acopio transitable al vaciarse y que corta el paso en cualquier sitio; quitar la hondonada de la regla 3 de terraformación). Contrasta cada cambio con el texto vigente de logistica/caminos (aprobada, 2026-11-26). Las preguntas [P-xx] se resuelven con su opción (a). Añade también en terraformación, caso límite de la entrada o la salida del río cerrada, la cita a la regla 2 de agua/hidrologia.
2. Pilares: production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md (principio transversal: avisos del estado y no de la predicción; marcas de trabajo de la obra; el agua no es una entidad; se valida la física, no el agua). Comprueba el punto del pilar 5 sobre el sitio marcado del árbol muerto.
3. Cámara y controles: Supr y Ctrl+Mayús+Z retiran un plano en cola; en Editar, Supr sobre un nodo de un plano en cola retira el plano entero; y lo acumulado de partida/tiempo de las revisiones duodécima a vigésima (Espacio y teclas 1-3 sobre el estado pedido; guarda contra el reflejo alargada con atraso; con pasos pendientes, pausar y cambiar de velocidad hacen efecto en el fotograma de la acción). Ver «Acciones pendientes» de partida/tiempo y los revisiones.md de herramientas-de-trazado.
4. Partida/tiempo: citas a logistica/caminos por sección en lugar de por número de línea; la fase 3 y sus dependencias nombran el reinicio por estación del aviso de isla del agua; las preguntas de agua/hidrologia que cita (l. 531 y 535) ya están cerradas salvo 2, 4, 5 y 6; caminos ya usa «paso» y no «tick».
5. Agua/hidrologia: el tramo del cauce cortado no se avisa nunca (decisión del usuario, 2026-11-26: un cauce no es una entidad, es orografía más agua; cortarlo para una presa o acumular agua es normal). Quita el aviso de tramo cortado (y su condición de aviso crítico) de la especificación y de pruebas.md; el estado interno del tramo puede quedarse si otra regla lo necesita. Deja sin efecto la confirmación anterior de «el aviso de tramo cortado se queda». Las inundaciones se siguen avisando, como mucho una vez por estación (interfaz/avisos). Alinea también sus requisitos de interfaz con interfaz/avisos: Inundado es crítico solo si cubre algo de la colonia (camino, obra, acopio o colono).
   - Inundación: además, una inundación ya avisada esa estación que pasa de cubrir solo terreno a cubrir algo de la colonia se vuelve a avisar, como crítica, una sola vez por inundación y estación (interfaz/avisos, regla 13).
   - Logistica/caminos (aprobada): en la regla 8, su caso límite «Si una isla aparece sin obra ni cambio del agua en su paso» y los requisitos visuales, la isla del agua con algún tramo Cortado en su borde (la que crea el Cortado y también la que aparece más tarde por un cambio de destino) no lleva contorno ni iconos «atrapado»; solo la señal de Cortado. Su aviso sigue siendo crítico y lleva la vista al tramo Cortado de menor identificador (decisiones del usuario, 2026-11-26; interfaz/avisos, reglas 6, 14 y 21).
6. Al terminar: actualiza fecha y revisiones.md de cada documento, ejecuta /indexar-docs y actualiza la memoria (project_estado_sesiones_2026_11_25).
```

## Documentos afectados
- `interfaz/herramientas-de-trazado` (especificación y pruebas)
- `mundo/terraformacion` (especificación y pruebas)
- `docs/00-vision/pilares.md`
- `interfaz/camara-y-controles`
- `partida/tiempo`
- `agua/hidrologia` (especificación y pruebas)
- `logistica/caminos` (regla 8 y requisitos visuales)
