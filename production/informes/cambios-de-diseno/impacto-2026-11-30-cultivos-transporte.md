---
titulo: Impacto — aprobación de cultivos y transporte (2026-11-30)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados: [docs/10-sistemas/agricultura/cultivos/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md]
---

# Impacto: aprobación de cultivos y transporte

Origen: `agricultura/cultivos`, `colonos/transporte` y `logistica/transporte`, aprobadas por el usuario el 2026-11-30. Sus propuestas a especificaciones aprobadas se aplicaron en modo admin (sesión `adm-prop`), con su entrada «Cambio admin (2026-11-30)» en cada `revisiones.md`.

| Documento | Cambio aplicado |
|---|---|
| logistica/almacenamiento | Frontera con transporte confirmada con los 8 ajustes; sin «provisional» en tierra y piedra sueltas ni en «En tránsito → Suelta» |
| logistica/caminos | `velocidad_base_m_s` pasa a colonos/transporte; caminos publica φ = v / v_base; rescate como comando de colocación |
| colonos/trabajo | Acarreo: «en el sitio» = «con viaje en curso», puestos con nivel, jornada de la colonia; dominio `agricultura` |
| colonos/atributos-y-habilidades | Logística y Agricultura confirmadas (ya existían) |
| colonos/necesidades, colonos/ocio | Contrato de intenciones con transporte confirmado (motivo `ocio` para el paseo) |
| construccion/obras, mundo/terraformacion | Pedidos de entrega, traslados y vaciados confirmados; la tierra corte→relleno del mismo encargo la llevan sus constructores |
| produccion/recursos-y-materiales | Fila de `comida` (grano y semilla); «En tránsito → Suelta» confirmado |
| produccion/zonas | Dominio `agricultura`, tipo `cultivo`, botón del campamento con la tercera opción |
| produccion/recoleccion | Frontera de la plantación de nopal; botón R27 con `cultivo` |
| ecologia/vegetacion | Celda con cultivo anual en curso no es libre (regla 18); `c_cult` y `T_cultivos` del cierre de ayer; sin escarda en el MVP |

## Pendiente
- `interfaz/capas-de-informacion` (sin especificar): capa «cultivos». Anotado en `docs/10-sistemas/interfaz/README.md`.
- Criterios de prueba nuevos en vegetación (celda con cultivo no libre) y recolección (frontera de la plantación): sin añadir.
- Granularidad de viajes cortos frente a pasos de 60 s: ADR del bucle de pasos.
