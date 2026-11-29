# Impacto: aprobación de seis especificaciones y decisiones del agua (2026-11-29)

Sesión auxiliar de la principal, modo admin, sin usuario delante.

## Aprobadas (A)
`colonos/trabajo`, `colonos/ciclo-de-vida`, `construccion/edificios`, `produccion/recoleccion`, `produccion/mineria` y `colonos/ocio`: especificacion.md y pruebas.md pasan a `estado: aprobado` (2026-11-29); cada revisiones.md lleva su «Aprobación (2026-11-29)».

## Propagaciones aplicadas (B)
| Documento aprobado | Cambio |
|---|---|
| colonos/necesidades | Regla 5b y pregunta 19 → J1 (jornada de la zona urbana). Pregunta 20 cerrada con la recomendada. Tabla de franjas derivada para puestos en edificios sin configurar (09:00–18:30); la tabla original queda para colonos sin puesto y niños |
| logistica/almacenamiento | Tipo `pila_de_material` (piedra y tierra); factores de apilado 1,5 y 1,2; lo extraído nace como montón |
| colonos/atributos-y-habilidades | Categoría Minería (Fuerza, Resistencia); pregunta 3 resuelta (orden trabajo → atributos → ciclo de vida; innatos al aplicarse `nacer`; horas del muerto descartadas) |
| interfaz/avisos | Tercer motivo de `edificio_sin_explotacion` |
| construccion/obras | Tipos de tramo de edificio; enlace a edificios |
| produccion/zonas | Enlace a edificios (dominio `mineria` y `extraccion` ya estaban) |
| agua/hidrologia | Fila de edificios: obstáculo de cota elevada (TR de obstáculos dinámicos) |
| mapa-de-sistemas | Seis filas a «aprobado (2026-11-29)»; fila 16b `produccion/mineria` nueva; `lena_arranque_min_m3` = 7 en la fila de necesidades |

Ya aplicadas antes (no tocadas): `extraccion` y dominio minería en zonas; vegetación (etiqueta de origen, estado por id); `colono_fallecido` en avisos; `edad_fin_infancia_anios` en necesidades; límites de la pila del campamento en la fila de `partida/inicio-y-fin` del mapa (el sistema no tiene especificación).

## Decisiones por la opción más simple (revisar)
- Atributos y material de los tramos de edificio en obras: cimientos Fuerza/Resistencia con material; muros y tejado Destreza/Fuerza con material; demolición Fuerza/Destreza sin material (copiados de muros, relleno y demolición). Edificios no los fijaba.
- `altura_pila_m` de `pila_de_material` = 1,5, como `pila_exterior`; rangos de los factores de piedra y tierra, de cosecha propia.
- Hidrología: solo la fila de Interacción. **Sin aplicar**: humedad lateral e infiltración bajo la huella, casos límite (crecida que rebasa la coronación, edificio que corta un cauce) y la regla 15 detallada; el TR va al registro.
- Las propuestas 3, 4 y 6 de ciclo de vida y las de trabajo (`f_edad_trabajo`) ya estaban recogidas; no se tocó nada.

## Agua (C)
`docs/30-investigacion/sintesis-agua.md`: sección «Decisiones del usuario (2026-11-29)» (W1–W12) y las 12 `[PREGUNTA]` cerradas. Hidrología no cambia hasta los ADR.

## Pendiente para la principal
- Registro TR (`requisitos-tecnicos.md`): TR nuevos de obstáculos dinámicos en el agua 2D y de acequias; ficha de spikes.
- `pruebas.md` de almacenamiento y de obras: casos de `pila_de_material` y de tramos de edificio.
- Trazabilidad: filas de zone-system, medicine, tools y ecology (propuesta de edificios).
- Memoria: seis especificaciones aprobadas (sumarlas al total de aprobadas), agua decidida con P1, `[PREGUNTA]` de hidrología (W12).
- `partida/inicio-y-fin` sin especificación: límites del campamento (4,0 y 6,0) y requisito de la pila.
