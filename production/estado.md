# Estado del proyecto

Una página con el estado de hoy; la actualiza la sesión principal al integrar. Lo anterior está en `production/informes/historial-de-estado.md`.
Última actualización: **2027-01-01, 19:00**, sobre `main` en `962c682e2`.

## Recuento
1281 historias: 872 hechas, **15 sin cerrar** (15 implementadas, 0 en curso; tope 20), 135 listas, 192 bloqueadas y 51 partidas.
`tools/contar-historias.ps1` avisa además de 16 con otro estado.

## Qué hay jugable
- El valle con río y agua dibujada, pausa, velocidades y reloj. Las obras se construyen al instante; no hay colonos.
- Caminos (sendero y pasarela), terreno (nivelar, excavar, rellenar, plano inclinado, terraza y muro) y acequias.
- Demoler un muro desde «Editar». La orilla reverdece.
- Todavía **no**: guardar ni cargar, ver el agua dentro de las acequias (017i) ni el nuevo degradado de la hierba (040b).
- Varias cosas visibles se cerraron sin que el usuario viera la captura: los fallos saldrán jugando.

## En curso
- `r1354-calidad-015`: sacar de `ValleyView` los muros, las pasarelas y el agua (calidad 015 y 016).
- Aparcadas con su trabajo guardado: `r1021-056` y `r323-montaje-019c-1a`.

## Sin cerrar (15)
- **Piden captura o medida:** caminos 042b, 042c y 043; obras 012b (espera el dibujo del agua), 016b, 016f, 017f y 036 (coste en reposo); hidrología 059.
- **De lógica, para cerrar en lote con el sí del usuario:** calidad 007 y 008, ciclo de vida 030 a 032, necesidades 018.

## Qué viene
- Épica `calidad-de-codigo`: tamaños, ciclos y cobertura (001 a 005), dividir lo grande (009, 019, 037).
- Hidrología 046b (hoy el agua honda congela la imagen) y justo después guardar y cargar, antes de sistemas nuevos.
- Montaje 049 (arrancar y cerrar con fallos): antes de sistemas nuevos; faltan contar sus archivos.
- Obras 060 (el soak construye zanjas, muros y acequias): falta contar sus archivos.
- Acequias: agua visible (045 → 017i) y jugarlas (016g). La 045 figura bloqueada por obras 043, que ya está hecha.
- Por escribir: pasarela que atraviesa un muro, dos fallos del plano de acequias, panel que salta y sombra dentada (PJ-6 a PJ-10).

## Bloqueos y riesgos
- La línea base del soak está caducada y no cubre acequias, zanjas ni muros.
- Última batería completa en verde: `c9ee8d331` (`informes/baterias/2027-01-01-bateria-d.md`). Lo integrado después aún no la ha pasado.
- `main` lleva más de 80 commits sin subir a GitHub; se sube solo con la próxima batería en verde.
- Siguen abiertas la vegetación 040b, 040b-2 y 040b-3 (listas) y rótulos y varios caminos en las pasarelas (042d y 042e, figuran bloqueadas).

## Decisiones y tareas pendientes del usuario
1. Revisar las capturas de la lista «Sin cerrar» y dar el sí al lote de las de lógica.
2. Renovar la línea base del soak, cuando la obra 060 esté hecha.
3. Dónde viven los lectores de la vista previa: nota al ADR-0016 (calidad 036).
4. Avisos de fallo al arrancar: recomendado, frase traducida y detalle técnico en inglés (montaje 049).
5. Bancos de prueba fuera de `src/`: proyecto o carpeta nueva (calidad 055).
6. Decimales en español: recomendada la coma.
7. Borrar a mano las ramas descartadas `sesion/r1032-degradado` y `sesion/r487-diagnostico-caminos` y la carpeta `.claude/worktrees/r248-montaje-034`.
8. Tarjeta gráfica mínima (D71).

## Dónde mirar
- Hallazgos abiertos: `production/informes/revisiones/hallazgos-abiertos.md`. Medidas de calidad: `medidas-calidad-2027-01-01.md`, en la misma carpeta.
- Épicas: `production/epics/indice.md`. Deuda: `production/informes/deuda-tecnica.md`.
- Sesiones y reclamos: `tools/reclamos.ps1 -Accion listar`.
