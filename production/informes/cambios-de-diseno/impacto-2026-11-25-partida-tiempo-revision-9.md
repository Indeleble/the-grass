# Impacto del cambio de diseño — partida/tiempo, novena revisión

Origen: `docs/10-sistemas/partida/tiempo/especificacion.md` (borrador) · 2026-11-25 · Cambio sin commit, sobre los de la octava revisión (`impacto-2026-11-25-partida-tiempo-revision-8.md`).

## Resumen del cambio
La novena revisión (`revisiones.md`) dio NEEDS REVISION con 2 bloqueos. Se corrigieron, junto con los recomendados de tiempo, con estas decisiones del usuario (2026-11-25):
- **Fase 4:** varios anuncios se entregan por anuncio (día, estación, año) y, dentro de cada uno, por identificador.
- **Contador de pasos:** cuenta el paso k desde la fase 3 (el anuncio lleva 4,565625 el primer día).
- **L128:** se quita el ejemplo «el rescate mueve colonos»; quién escribe la posición lo declaran caminos y colonos.
- **Reloj a 50x:** la hora exacta se lee en pausa (contrato de luz fija); el indicador de fase queda como mejora.
- **Cambios de estación y año** de los sistemas internos (suelo, vegetación, cultivos, reinicio del aviso por estación de caminos): pasos diarios internos de la fase 3. Solo clima cambia en la fase 5.
- **Comandos de sistemas y mods que ya no son válidos** al aplicarse: rechazo sin cambiar el estado, error de su emisor, sin registro ni aviso.
- **Aviso agrupado de órdenes rechazadas:** lleva a la primera en orden de cola y, repetido, recorre las demás.

También: mensajes de los rechazos por F4 y por latencia; decimales exactos en milésimas; L130 limitado a las fases 1 a 4; menores de cifras y tablas; en `pruebas.md`, CA-30(e) y CA-34 con datos que aíslan la causa, CA-23e(e), CA-23g y CA-23h nuevos y varios criterios divididos.

## Qué queda afectado

| Documento | Estado | Qué suponía | Qué dice ahora tiempo | Resolución |
|---|---|---|---|---|
| `agua/hidrologia` (borrador) | ⚠️ Revisar | L142: extracciones «al empezar cada paso hidrológico», sin definir; L144: «se ve desde el paso siguiente» para todo | Comandos en la fase 1; caminos lee en la fase 3 lo que hidrología acaba de escribir | **Aplicado** bajo F0: «paso hidrológico» definido; extracciones como comandos de la fase 1; fecha del inicio del paso para el río; qué ve cada proceso. L315 «nueve revisiones»; L425 «tick» pasa a «paso» |
| `logistica/caminos` (borrador) | ⚠️ Revisar | L235: Cortado y Construido sin fase | Proceso por paso de la fase 2, antes del rescate | **Aplicado** en L235 y L239 |
| `interfaz/herramientas-de-trazado` (borrador) | ⚠️ Revisar | L198: el aviso «lleva la vista a él» | Primera en orden de cola y recorrido | **Aplicado** en L198 |
| `interfaz/ciclo-de-luz` (borrador) | ⚠️ Revisar | L45: «la hora se sigue leyendo en el reloj» | A 50x la hora exacta se lee en pausa | **Pendiente:** se aplica al redactarla con `/design-system` |
| `interfaz/camara-y-controles` (aprobada) | 🔴 Sin cambios nuevos | — | — | Sigue pendiente lo de los informes de la séptima y la octava (modo admin) |

Sin efecto: la descripción del juego, los pilares, el prototipo D18, `mapa-de-sistemas.md` y `agua/hidrologia/pruebas.md`.

## Sigue abierto
- Pozos en F0 de hidrología (paso 6): qué extracciones atiende el acuífero frente a las de la fase 2, sin contarlas dos veces. Hoy no hay pozos.
- `colonos` (sin especificación) y caminos: quién escribe la posición de un colono rescatado.
- `interfaz/avisos` (sin especificación): vida e historial del aviso informativo.

## Siguiente paso
- `/indexar-docs`.
- Décima revisión de `partida/tiempo` en una sesión nueva.

Verdict: **COMPLETE**
