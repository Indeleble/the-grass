# Historia 039: Coste con el valle verde y revisión final

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 032b y la 038
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-039-coste-y-revision-final
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»; «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-41
**Requisitos**: TR-veg-003, TR-veg-007
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21)
**Versión del ADR**: 0002 = 2026-12-01, 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Ninguno nuevo
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] El cierre del día a 4 km, con todo el valle cambiando de verdor, cabe en 50 ms (ADR-0002), y se anota cuánto se lleva la hierba.
- [ ] Soak de 10 días, dos veces, con el mismo hash.
- [ ] En el juego real, el usuario cava una zanja, ve llegar el agua y ve reverdecer la orilla; hace una presa y ve que su hierba sigue verde al final del verano, mientras donde el agua se retira se agosta. Capturas revisadas. Sin evaporación, eso se ve en la orilla de la que el río se retira en verano o al quitar el agua de una zanja o una presa (038, «Consecuencias»); si la orilla del río no se aprecia, se le dice al usuario, no se añade una regla.
- [ ] Ribera del río real (lo que la 038 no ve, porque repite fotos de agua sobre un cauce de prueba): en el juego real, sin tocar nada, se cuentan con `run_script` las celdas de la ribera con hierba (verde o seca) al final de la primavera del año 1 y del año 2 (días 15 y 75). Las del año 2 son al menos el 90 % de las del año 1, y mayores que 0; si no, se le dice al usuario con los números. Más allá del año 2 el valle real no se comprueba. `[PREGUNTA: aplicada la recomendada: parar en el año 2; llegar al año 10 son 600 días de juego, unas 13 h al ritmo del soak]`
- [ ] Borde del mapa (repaso r1033 de la 032b): captura por donde entra y sale el río, a 150 m y a la distancia máxima, con la orilla verde: el usuario decide si acepta que la hierba acabe en el borde (ADR-0017 D6). Si no, se escribe una historia de render para que el faldón copie también el verde.
- [ ] Cámara en movimiento (032b): con el valle reverdecido, mover y girar la cámara a la altura normal de juego: la hierba no hierve ni parpadea.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Si no cabe en el presupuesto, el arreglo es una historia nueva; aquí no se optimiza.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- production/informes/evidencias/vegetacion-039/ (capturas y medidas)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 032b, 038.
- Desbloquea: ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
