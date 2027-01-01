# Historia 042: Prototipo del dibujo de acequias de menos de 0,5 m

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Prototipo (se descarta; no pasa a `src/`)
> **Estimación**: 1 día como mucho
> **Rama**: sesion/r1295-042
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1295: prototipo hecho; PROCEED del usuario)

## Contexto
**Origen**: el dibujo actual guarda cada 0,25 m la distancia al borde. Con 0,2 m de ancho, el eje puede quedar entre dos muestras que dicen «fuera», y la acequia desaparece a trozos. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §5.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**ADR**: ADR-0017 (aprobado), D5 y notas del 2026-12-28 y del 2026-12-29.
**Pregunta**: ¿se puede dibujar bien una acequia de 0,2 m sin gastar más memoria?

## Opciones
- **A (la primera que se prueba)**: distancia **al eje, con signo** (izquierda o derecha), más el ancho y el hondo, en cuatro canales de 16 bits. Misma memoria que hoy (68 MB con 512 teselas). Riesgo: uniones y puntas, donde cambia el signo.
- **C (solo si A falla)**: muestra cada 0,125 m, solo en las teselas con acequias de menos de 0,5 m (0,53 MB más por tesela).
- Reserva final, D: pintarla sin relieve por debajo de 0,3 m.

Ajustes comunes: pie del talud `mín(0,15 m, 0,3 × ancho)`, pendiente del talud según el hondo y avance del rayo ≤ ¼ del ancho.

## Criterios de aceptación (fijados antes de medir)
Escena: anchos de 0,2, 0,3, 0,5 y 1 m; hondos de 0,2 y 1 m; rectas a 0°, 20° y 45°; arco de 2 m de radio; T, cruz y puntas; uniones de anchos distintos (0,2 con 1 m).
- [ ] Sin cortes ni dientes a 10 y 40 m, con cámara alta y baja. — Cumple salvo a 40 m con cámara baja: las de 0,2 y 0,3 m salen a puntos (017j).
- [x] El borde dibujado se desvía ≤ 3 cm del teórico, medido en la captura.
- [x] Rehacer una tesela cuesta ≤ 2 ms.
- [x] Terreno ≤ 2,5 ms de GPU en las vistas de la 017a. — 2,45 ms la peor, sin la máquina en reposo.
- [ ] De 0,5 y 1 m, nada peor que en la 017e.
- [x] Informe con capturas para el usuario, veredicto PROCEED, PIVOT o KILL (lo decide el usuario) y sección `## Destino` con cada decisión y su historia (043, 045 o 017j), según `.claude/rules/spikes.md`.

## Archivos
Producción: 0. Todo en `prototypes/ancho-minimo-acequia/` (nombre propuesto). La fila de `prototypes/indice.md` la escribe la principal al integrar.

## Fuera de alcance
- De lejos, donde 0,2 m es menos de un píxel: [017j](historia-017j-la-acequia-de-lejos.md). El agua de dentro: 017g y 017h.

## Deuda
- Ninguna: se descarta.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 017e (Implementada).
- Desbloquea: 043.
- Puede ir en paralelo con el agua (034 a 040).

## Evidencias
**Exigido**: informe, medidas y capturas revisadas por el usuario.
**Informe**: [INFORME.md](../../../prototypes/ancho-minimo-acequia/INFORME.md). **Veredicto: PROCEED** con la variante «A con dirección», decidido por el usuario el 2027-01-01; las puntas rectas y las paredes casi verticales se aceptan (se pueden mirar más adelante).
**Fallo inicial**: N/A (prototipo).
**Verde final**: N/A (prototipo).

## Revisión de código
Prototipo, sin código de producción. Revisión de la principal en production/informes/revisiones/previa-r1295-042.md: aprobada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (N/A: prototipo)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado. (N/A: prototipo)

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
