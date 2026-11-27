# Impacto del cambio: zonas, obras y necesidades sobre documentos aprobados

Origen: borradores `produccion/zonas`, `construccion/obras` y `colonos/necesidades` (2026-11-27) · Aprobado por el usuario el 2026-11-27 («recomendadas en todas») · Aplicado por la sesión principal en modo admin.
Las tres carpetas de origen las cierra otra sesión en su worktree: esta propagación no las ha tocado.

## Cambio resumido
Los tres borradores proponen cambios a documentos aprobados. El usuario aprobó los ocho siguientes; todos los documentos conservan `estado: aprobado` y llevan en su `revisiones.md` la entrada «Cambio aprobado por el usuario (2026-11-27)».

| # | Documento | Cambio | Origen |
|---|---|---|---|
| 1 | `logistica/almacenamiento` | Contrato con zonas confirmado (cuenta todo lo colocado, un edificio desde que se coloca aunque esté en obra); «mientras no exista zonas» solo para validación; enlace a obras; `pila_exterior` admite `comida` | Zonas, regla 9 y contrato; necesidades, N4 |
| 2 | `logistica/caminos` | Regla 11: el desmantelamiento de pasarela se puede cancelar (vuelve a Construido o Cortado, el trabajo se pierde); celdas de trabajo = los dos extremos; enlace a obras | Obras, P6 |
| 3 | `mundo/terraformacion` | Enlace a `construccion/obras` | Obras |
| 4 | `interfaz/avisos` | `colono_en_carencia` (crítico) y `sin_existencias` (informativo); obras sin avisos en el MVP; sin aviso por falta de refugio | Necesidades, regla 24 y P11; obras, P5 |
| 5 | `colonos/atributos-y-habilidades` | Pregunta 7 resuelta (panel de zona de zonas; capas solo lo presenta); jornada de necesidades confirmada | Zonas; necesidades, regla 7 |
| 6 | `produccion/recursos-y-materiales` | `comida` (kg) y `ceniza` (m³) en el catálogo; quemar leña es un comando; ceniza en montón suelto | Necesidades, reglas 15 y 26 |
| 7 | `mundo/generacion-del-mapa` | `lena_arranque_min_m3` de 3 a 5 (`data/` no existe aún) | Necesidades, P9 |
| 8 | `partida/tiempo` | Pregunta 1 resuelta (jornada fija; D31 recorta por el final de una franja de trabajo); validación cruzada del horario | Necesidades, P1 y regla 6 |

Además, como principal: `mapa-de-sistemas.md` (pregunta 4 cerrada; dependencias de las filas 10 y 17) y `requisitos-tecnicos.md` (TR-zonas-001 a 003, TR-obras-001 a 004, TR-nec-001 a 004).

## Sin efecto
- `logistica/almacenamiento`: límites por defecto, prioridades, preparación, paso y destino de lo retirado no cambian; la comida entra con límite sin tope.
- `produccion/zonas` no reabre ninguna decisión de almacenamiento (su contrato lo dice).
- Comprobación de V21 de generación con 5 m³: bastan 25 plantas de chopo (0,2 m³ de leña por planta) frente a las 40 de `plantas_arranque_max`; se cumple.
- Franjas de tiempo y horario de necesidades: `dormir` (22:00–06:00) y `trabajo` (07:30–12:00, 13:30–17:00) coinciden.

## Revisar (borradores, no tocados aquí)
- `produccion/zonas`, `construccion/obras` y `colonos/necesidades`: la otra sesión debe dejar sus textos coherentes con lo aplicado (en especial, listar a recursos, avisos, tiempo y generación como dependencias con cambio hecho).
- `pruebas.md` de los aprobados tocados: no se han editado. Candidatos a criterio nuevo: almacenamiento (comida en `pila_exterior`), caminos (cancelar un desmantelamiento; CA-62p a CA-62t), avisos (los dos tipos nuevos), recursos (comida, ceniza y quemar como un solo comando), tiempo (CA del caso 9). Hay que pasarlos por `/propagate-design-change` o la sesión que escriba pruebas.
- `interfaz/capas-de-informacion` (sin especificación): presentará el panel de zona, que es de zonas.

## Probablemente obsoleto
- Ninguno.

## Documentos aprobados: cambios propuestos
- Ninguno pendiente: los ocho se han aplicado.

## Fuera de alcance
- `data/`: no existe. No se ha creado la clave `lena_arranque_min_m3`.
- ADRs e historias: no se han tocado.
- TR de zonas, obras y necesidades distintos de los pedidos (esquema de `data/`, render del contorno, panel de zona, orden de la fase 2, guardado de obras y de necesidades): quedan en las secciones «Pendiente de arquitectura» de sus borradores, sin TR.

## Decisiones pendientes para el usuario
1. **Masa de la ceniza.** Recursos exige masa por unidad (F2); necesidades no la define. Sin ella, transporte no puede cargar ceniza.
2. **Umbrales de montón de `comida` (kg) y de la ceniza (m³).** Recursos pide umbrales propios para cada recurso fuera de m³ (parámetro `umbrales_monton_m3`); no hay valores.
3. **Etiqueta `alimento` en la lista de etiquetas de `data/`.** La lista de contenido de recursos cita solo construcción, combustible y relleno; las etiquetas `alimento` y `enmienda` ya figuran en la regla 5 pero no en esa lista.
4. **Ceniza sin tipo de almacenamiento.** Ningún tipo la admite, así que nunca es existencia ni reservable; si algún día se quiere recogerla, hace falta un tipo o una regla de procesos.
5. **Histéresis y cadencia de los dos avisos nuevos** (regla 13 de avisos, «Cambio de estación», enfriamiento de pausa): `colono_en_carencia` es crítico y de estado, pero necesidades no dice cuándo se repite ni cuánto dura su histéresis. Se aplica la regla general; confirmar.
6. **Pruebas de los aprobados** (ver «Revisar»): decidir quién las escribe.

## Decisiones del usuario aplicadas (2026-11-27)
Sesión principal en modo admin. Los seis primeros puntos de arriba, resueltos así:
1. **Masa de la ceniza:** 600 kg/m³, provisional hasta el soak. Definida en `colonos/necesidades` (parámetros y regla 26) y en la tabla de parámetros de `produccion/recursos-y-materiales`.
2. **Umbrales de montón:** decisión del usuario, distinta de la recomendación: sin umbral mínimo; cualquier cantidad > 0 forma un montón visible, para todos los recursos. En recursos, el parámetro `umbrales_monton_m3` pasa a `escalones_monton_m3` (solo gradúa el tamaño). Ningún otro documento citaba umbrales de montón; nada queda sin resolver. `comida` y ceniza usan el escalón pequeño hasta declarar los suyos.
3. **Etiquetas `alimento` y `enmienda`:** añadidas a la lista de etiquetas de uso de `data/` en recursos.
4. **Ceniza sin almacenamiento ni reserva:** aceptado; anotado en recursos y necesidades («su uso llegará con procesos o el compost»).
5. **Avisos nuevos:** usan la regla 13 general de avisos; anotado en necesidades y en la entrada de revisiones de avisos.
6. **Criterios nuevos en `pruebas.md`:** almacenamiento CA-64; caminos CA-93; avisos CA-106 y CA-107; recursos CA-41 y CA-42 (y CA-29 y CA-34 con el nombre nuevo del parámetro); tiempo CA-54.

Sin aplicar, por decisión del usuario: la pregunta 7 del encargo queda para las `/design-review` de los borradores.
Documentos aprobados con entrada «Cambio aprobado por el usuario (2026-11-27)» nueva en su `revisiones.md`: recursos-y-materiales, almacenamiento, caminos, avisos y tiempo.
