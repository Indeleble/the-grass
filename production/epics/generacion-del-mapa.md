# Épica: Generación del mapa
> **Capa**: Base · **Estado**: Lista · **Historias**: 33 (18 hechas, 9 implementadas sin cerrar, 6 bloqueadas; contadas en las cabeceras el 2026-12-13)
> **Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` · **Módulo**: Generación (en `src/Simulation`, valores en `data/mundo/`)
> **Manifiesto de control**: 2026-12-08b · Creada el 2026-12-10 por orden del usuario, sin informe de puerta de fase propio.

## Visión general
Crea con una semilla el valle de 4 km que cruza un antiguo río casi seco: relieve (laderas, terrazas, lecho seco, cauce y meandros), columna de estratos, mapa estático del agua, afloramientos, vegetación inicial y punto de inicio viable. Determinista, nunca falla con datos validados y entrega el terreno a hidrología.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0009 | Esqueleto analítico en C# puro, fases puras por trozo y remate global, regeneración de un trozo con el registro de correcciones | aprobado |
| ADR-0008 | Rejilla del terreno donde se escribe el resultado | aprobado |
| ADR-0005 | Azar determinista por clave | aprobado |
| ADR-0007, ADR-0021 | Sustratos y rasgos como datos; mods | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-mapa-002 | Generación en 60 s o menos para 4 km | ✅ ADR-0009 D13 (días de G y Terrain3D con ventana sin medir) |
| TR-mapa-003 | Determinismo e independencia del orden | ✅ ADR-0009 D6, D7 |
| TR-mapa-004 | Segundo plano con progreso y cancelación | ✅ ADR-0009 D12 |
| TR-mapa-006 | Sustratos y rasgos por datos | ✅ ADR-0007, ADR-0021 |
| TR-mapa-007 | Datos expuestos, registro de correcciones, ganchos de prueba | ✅ ADR-0009 D11 |
| TR-mapa-008 | Técnica del esqueleto | ✅ ADR-0009 D1 a D5, D14 |
| TR-mapa-009 | Sin funciones trascendentes en las comparaciones | ✅ ADR-0009 D6, D9 |
| TR-mapa-010 | El agua asentada no entra en el hash del valle | ✅ ADR-0009 D11 |

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | Catálogo de sustratos | Datos | Hecha | ADR-0007, ADR-0021 |
| 002 | Parámetros de generación y rangos | Datos | Hecha | ADR-0009, ADR-0007 |
| 003 | Restricciones entre parámetros | Datos | Hecha | ADR-0009 |
| 004 | Especies provisionales | Datos | Hecha | ADR-0007, ADR-0009 |
| 005 | Normalizar la semilla | Lógica | Hecha | ADR-0009 |
| 006 | Fases, progreso y cancelación | Lógica | Hecha | ADR-0009, ADR-0005 |
| 007 | Eje del valle y cauce | Lógica | Hecha | ADR-0009, ADR-0004 |
| 008 | Bandas y terrazas | Lógica | Hecha | ADR-0009 |
| 009 | Zona de inicio | Lógica | Hecha | ADR-0009 |
| 010 | Ramblas y meandros | Lógica | Hecha | ADR-0009 |
| 011 | Ruido, recorte e hilos | Lógica | Hecha | ADR-0009 |
| 012 | Drenaje y registro | Lógica | Hecha | ADR-0009 |
| 013 | Afloramientos y roca | Lógica | Hecha | ADR-0009 |
| 014 | Forma del valle y estratos | Lógica | Hecha | ADR-0009, ADR-0008 |
| 015 | Mapa estático del agua | Lógica | Hecha | ADR-0009 |
| 016 | Vegetación de arranque | Lógica | Hecha | ADR-0009 |
| 017 | Dispersas, ribera y nopalera | Lógica | Hecha | ADR-0009 |
| 018 | Entrega, hash y trozo suelto | Integración | Hecha | ADR-0009 |
| 019 | Garantías sobre 100 semillas | Lógica | Hecha | ADR-0009 |
| 020 | Volcado a la rejilla | Integración | Hecha | ADR-0009, ADR-0008 |
| 021 | Asentamiento del agua | Integración | Partida (2026-12-17) en 021a, 021b y 021c | ADR-0009, ADR-0001 |
| 021a | Agua asentada en la raíz | Integración | Hecha | ADR-0009, ADR-0001, ADR-0024 |
| 021b | Paso de asentamiento en la creación | Integración | Hecha | ADR-0024, ADR-0029 |
| 021c | Días del solver en el asentamiento | Integración | Bloqueada (021b, día real del solver, medida con ventana) | ADR-0001, ADR-0009, ADR-0024 |
| 022 | Barrido y tiempo | Integración | Bloqueada (SimCli, vista, 021) | ADR-0009 |
| 023 | Comprobaciones de CA-12c, CA-12d y CA-05b | Lógica | Hecha | ADR-0009 |
| 024 | Paredes de rambla sobre escarpe | Lógica | Hecha | ADR-0009 |
| 025 | Umbral de boca con la caída del valle | Lógica | Hecha | ADR-0009 |
| 026 | Sección del canal profundo | Lógica | Hecha | ADR-0009 |
| 027 | Ancho de rambla al borde exacto (D13) | Lógica | Hecha | ADR-0009 |
| 028 | Escarpes oblicuos bajo la rambla | Lógica | Hecha | ADR-0009 |
| 029 | Cauce sin celdas salientes | Lógica | Hecha | ADR-0009 |
| 030 | Ramblas con trazado natural | Lógica | Bloqueada | ADR-0009 |
| 031 | Meandro abandonado y charca con forma natural | Lógica | Bloqueada | ADR-0009 |
| 032 | Garantías sobre 100 semillas y línea base del soak con formas naturales | Integración | Bloqueada | ADR-0009 |
| 033 | Claves de forma natural de ramblas y meandros en `data/` | Datos | Bloqueada | ADR-0009 |
| 034 | [Matriz de extremos reducida de las garantías del valle (M1 de la revisión r358)](../stories/generacion-del-mapa/historia-034-matriz-de-extremos-reducida.md) | Lógica | Lista | ADR-0009 |
| 035 | [Limpieza de la generación: punto de inicio y paso de las polilíneas (m1 y m2 de r358)](../stories/generacion-del-mapa/historia-035-limpieza-de-la-generacion.md) | Lógica | Lista | ADR-0009 |
| 036 | [El ruido no hunde la orilla de las ramblas y el drenaje respeta la altura máxima](../stories/generacion-del-mapa/historia-036-drenaje-y-ramblas-sin-excesos.md) | Lógica | Lista | ADR-0009 |
| 037 | [La generación entrega la línea central del cauce con su orilla](../stories/generacion-del-mapa/historia-037-linea-central-del-cauce.md) | Lógica | Lista | ADR-0009 |
| 038 | [Una sola tangente en grados (TD-456)](../stories/generacion-del-mapa/historia-038-una-sola-tangente-en-grados.md) | Lógica | Lista | ADR-0002, ADR-0009 |
| 038b | [La tangente en grados de Content (TD-456)](../stories/generacion-del-mapa/historia-038b-la-tangente-en-grados-de-content.md) | Lógica | Lista | ADR-0002, ADR-0009 |

## Dependencias
- Rejilla del terreno. Hidrología y vegetación: con dobles o contrato provisional hasta que existan sus épicas (el agua asentada llega con hidrología).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md` verificados; los que dependan de hidrología o vegetación quedan anotados como pendientes.
- /soak-test sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).

## Cambio de diseño del 2026-12-30 (comida que se estropea y nopal)
La nopalera de arranque pasa de 974 a 1.200 (CN6); el dato y la historia 017 siguen en 974 hasta entonces. Filas pendientes en [comida-y-nopal](comida-y-nopal.md). Ninguna historia cerrada se reabre.
